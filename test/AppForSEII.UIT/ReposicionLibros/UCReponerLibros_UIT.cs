using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // Pruebas funcionales (Selenium + PageObject) del CU 2: "Como cliente quiero reponer libros".
    // Cada metodo corresponde a un caso del documento "TC - Reposicion Libros" (ids UC2_x).
    // Cada test restablece la BD al empezar (ReposicionDbReset): los 5 libros de prueba con stock 0
    // y el resto con stock, por lo que los tests se pueden repetir sin scripts manuales.
    public class UCReponerLibros_UIT : UC_UIT
    {
        // Un PageObject por pantalla: lista de libros, datos de la reposicion y recibo
        private readonly ListLibrosParaReponer_PO listLibros;
        private readonly CreateReposicion_PO createReposicion;
        private readonly DetailReposicion_PO detailReposicion;

        // Libros de prueba (los 5 que tienen stock 0 en la BD de pruebas; el quinto, Clean Code, solo aparece en el filtro)
        private const string titulo1 = "Dune";
        private const string autor1 = "Frank Herbert";
        private const string genero1 = "Ciencia ficción";

        private const string titulo2 = "El hobbit";
        private const string autor2 = "J. R. R. Tolkien";
        private const string genero2 = "Fantasía";

        private const string titulo3 = "Frankenstein";
        private const string autor3 = "Mary Shelley";
        private const string genero3 = "Terror";

        private const string titulo4 = "Matilda";
        private const string autor4 = "Roald Dahl";
        private const string genero4 = "Infantil y juvenil";

        // Comentario valido: entre 20 y 100 caracteres
        private const string comentarioValido = "Reposicion urgente para la tienda";

        // Se ejecuta antes de CADA test: deja la BD limpia, abre la pagina y crea los PageObjects
        public UCReponerLibros_UIT(ITestOutputHelper output) : base(output)
        {
            ReposicionDbReset.Reset(); // estado inicial de la BD antes de cada test
            Initial_step_opening_the_web_page();
            listLibros = new ListLibrosParaReponer_PO(_driver, _output);
            createReposicion = new CreateReposicion_PO(_driver, _output);
            detailReposicion = new DetailReposicion_PO(_driver, _output);
        }

        // Usuario con el que se ejecuta el caso de uso. La especificacion del CU 2 pide estar conectado como
        // Admin (elena). Si se quisiera probar como cliente bastaria con poner peter@uclm.es / OtherPass12$.
        private const string usuario = "elena@uclm.es";
        private const string password = "Password1234%";

        // Precondicion comun: iniciar sesion como Admin y entrar en "Reponer libros" desde el menu
        private void InitialStepsForReponerLibros_UIT()
        {
            Perform_login(usuario, password);
            listLibros.ClickWhenReady(By.Id("CreateReposicion"));
        }

        // Precondicion comun 2: elegir los libros y pasar a la pantalla de datos de la reposicion
        private void GoToCreateReposicion(params string[] titulos)
        {
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(titulos);
            listLibros.PressReponer();
        }

        // ---------- AF1: filtrar por autor y genero ----------
        [Theory]
        [InlineData("Todos", "Todos", 5)]
        [InlineData(autor1, "Todos", 1)]
        [InlineData("Todos", genero2, 1)]
        [InlineData(autor3, genero3, 1)]
        [InlineData(autor1, genero2, 0)]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_1_AF1_filtrarPorAutorYGenero(string autor, string genero, int esperados)
        {
            //Arrange: todos los libros disponibles (titulo, autor, genero) para saber cual se espera tras filtrar
            var todos = new List<string[]> {
                new[] { titulo1, autor1, genero1 }, new[] { titulo2, autor2, genero2 },
                new[] { titulo3, autor3, genero3 }, new[] { "Clean Code", "Robert C. Martin", "Informática" },
                new[] { titulo4, autor4, genero4 } };
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.FilterLibros(autor, genero);
            //Assert: 0 = mensaje de lista vacia; 1 = ese libro concreto; 5 = al menos 5 filas (sin filtro)
            if (esperados == 0)
            {
                Assert.True(listLibros.NoLibrosMessageShown());
            }
            else if (esperados == 1)
            {
                var uno = todos.First(t => (autor == "Todos" || t[1] == autor) && (genero == "Todos" || t[2] == genero));
                Assert.True(listLibros.CheckListOfLibros(new List<string[]> { uno }));
            }
            else
            {
                Assert.True(listLibros.CountLibros(esperados) >= esperados);
            }
        }

        // ---------- Flujo basico: seleccionar, rellenar datos, confirmar y ver el recibo ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_2_FlujoBasico_ReponerLibro()
        {
            //Arrange: recibo completo que esperamos ver (el objeto entero, no atributos sueltos)
            var expected = new ReposicionRecibo("Pedro", "Garcia Lopez", "600123456", "PayPal", comentarioValido,
                DateOnly.FromDateTime(DateTime.Now), 36.84m, // Matilda: 18,42 x 2 unidades
                new List<ReciboLibro> { new ReciboLibro(titulo4, autor4, 2) });
            //Act
            GoToCreateReposicion(titulo4);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "PayPal", comentarioValido);
            createReposicion.PressReponerLibros();
            createReposicion.CheckDialogText("¿Quieres continuar con la reposición");
            createReposicion.ConfirmDialog();
            //Assert: el recibo que muestra la web es igual al esperado
            Assert.Equal(expected, detailReposicion.GetRecibo());
        }

        // ---------- El comentario es opcional ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_3_FlujoBasico_SinComentario()
        {
            //Act
            GoToCreateReposicion(titulo3);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "Visa", "");
            createReposicion.PressReponerLibros();
            createReposicion.ConfirmDialog();
            //Assert: sin comentario el recibo lo muestra vacio
            var expected = new ReposicionRecibo("Pedro", "Garcia Lopez", "600123456", "Visa", "",
                DateOnly.FromDateTime(DateTime.Now), 11.40m, // Frankenstein: 5,70 x 2 unidades
                new List<ReciboLibro> { new ReciboLibro(titulo3, autor3, 2) });
            Assert.Equal(expected, detailReposicion.GetRecibo());
        }

        // ---------- AF2: cancelar la confirmacion ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_4_AF2_CancelarConfirmacion()
        {
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "Visa", "");
            createReposicion.PressReponerLibros();
            createReposicion.CancelDialog();
            //Assert: seguimos en el formulario con los libros
            Assert.True(createReposicion.CheckListOfReposicionItems(
                new List<string[]> { new[] { titulo1, autor1 } }));
        }

        // ---------- AF3: modificar libros seleccionados desde la pagina de datos ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_5_AF3_ModificarLibrosSeleccionados()
        {
            //Act
            GoToCreateReposicion(titulo1, titulo2);
            createReposicion.PressModifyLibros();
            listLibros.OpenCart();
            //Assert: los libros siguen en el carrito
            Assert.True(listLibros.IsLibroInCart(titulo1));
            Assert.True(listLibros.IsLibroInCart(titulo2));
        }

        // ---------- AF4: quitar un libro del carrito ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_6_AF4_QuitarLibroDelCarrito()
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1, titulo2 });
            listLibros.OpenCart();
            listLibros.RemoveLibroFromCart(titulo2);
            //Assert
            Assert.True(listLibros.IsLibroInCart(titulo1));
            Assert.True(listLibros.IsLibroNotInCart(titulo2));
        }

        // ---------- AF5: boton Reponer deshabilitado sin libros ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_7_AF5_BotonReponerNoDisponible()
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1 });
            listLibros.OpenCart();
            listLibros.RemoveLibroFromCart(titulo1);
            //Assert
            Assert.True(listLibros.IsReponerDisabled(), "El boton Reponer deberia estar deshabilitado");
        }

        // ---------- AF6: cantidad de reposicion menor que 2 ----------
        [Theory]
        [InlineData(1)]
        [InlineData(0)]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_8_9_AF6_CantidadMenorQueDos(int cantidad)
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1 });
            listLibros.OpenCart();
            listLibros.SetCantidad(titulo1, cantidad);
            listLibros.PressReponer();
            //Assert
            Assert.True(listLibros.CheckDialogError("La cantidad de reposición debe ser mayor que 1"));
        }

        // ---------- AF7: modificar la cantidad ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_10_AF7_ModificarCantidad()
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1 });
            listLibros.OpenCart();
            listLibros.SetCantidad(titulo1, 5);
            //Assert: precio 18,35 x 5 = 91,75
            Assert.True(listLibros.CartTotalIs(91.75m), "Total del carrito incorrecto");
        }

        // ---------- AF8: datos obligatorios / formato ----------
        // viaApi = false: la propia pagina detecta el dato vacio y muestra un dialogo de error.
        // viaApi = true: la pagina deja continuar, el usuario confirma y es la API la que rechaza los datos.
        [Theory]
        [InlineData("", "Garcia", "Lopez", "600123456", false, "Faltan datos obligatorios por rellenar")]
        [InlineData("Pedro", "", "Lopez", "600123456", false, "Faltan datos obligatorios por rellenar")]
        [InlineData("Pedro", "Garcia", "", "600123456", true, "Por favor, indica tu segundo apellido")]
        [InlineData("Pedro", "Garcia", "Lopez", "", false, "Faltan datos obligatorios por rellenar")]
        [InlineData("Pedro", "Garcia", "Lopez", "abc", true, "The Telefono field is not a valid phone number")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_11_15_AF8_ErroresDatosObligatorios(string nombre, string ap1, string ap2,
            string telefono, bool viaApi, string expectedError)
        {
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.FillInReposicionInfo(nombre, ap1, ap2, telefono, "Visa", "");
            createReposicion.PressReponerLibros();
            if (viaApi)
            {
                Assert.True(createReposicion.CheckDialogText("¿Quieres continuar con la reposición"));
                createReposicion.ConfirmDialog();
            }
            //Assert
            Assert.True(createReposicion.CheckDialogText(expectedError), $"Error esperado: {expectedError}");
        }

        // ---------- AF9: comentario fuera de longitud ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_16_AF9_ComentarioDemasiadoCorto()
        {
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "Visa", "corto");
            createReposicion.PressReponerLibros();
            //Assert: mensaje del ValidationSummary
            Assert.True(createReposicion.CheckValidationError("minimum length of 20"));
        }

        // ---------- AF10: quitar todos los libros en la pagina de datos ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_17_AF10_QuitarTodosLosLibrosEnElFormulario()
        {
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.RemoveLibro(titulo1);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "Visa", "");
            createReposicion.PressReponerLibros();
            //Assert
            Assert.True(createReposicion.NoLibrosMessageShown());
            Assert.True(createReposicion.CheckDialogText("Debes incluir al menos un libro para reponer"));
        }

        // =====================================================================
        // Casos añadidos para cubrir toda la especificacion del CU 2
        // =====================================================================

        // ---------- Paso 2: la lista muestra los datos de cada libro ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_18_FlujoBasico_ListaMuestraDatosDelLibro()
        {
            //Arrange: fila completa esperada de Dune (objeto entero)
            var expected = new LibroFila(titulo1, autor1, genero1, new DateOnly(1965, 1, 25), 18.35m);
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.CountLibros(5); // espera a que cargue la tabla
            //Assert
            Assert.Equal(expected, listLibros.GetLibroFila(titulo1));
        }

        // ---------- Paso 3-4: varios libros y precio total del carrito ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_19_FlujoBasico_TotalConVariosLibros()
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1, titulo2 });
            listLibros.OpenCart();
            //Assert: (18,35 + 13,42) x 2 unidades = 63,54
            Assert.True(listLibros.CartTotalIs(63.54m), "Total del carrito incorrecto");
        }

        // ---------- Paso 5: la pantalla de datos muestra los libros elegidos ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_20_FlujoBasico_PantallaDatosMuestraLibros()
        {
            //Arrange
            var expected = new List<ReposicionItemFila> {
                new ReposicionItemFila(titulo1, autor1, 18.35m, 2),
                new ReposicionItemFila(titulo2, autor2, 13.42m, 2) };
            //Act
            GoToCreateReposicion(titulo1, titulo2);
            createReposicion.CheckListOfReposicionItems(new List<string[]> { new[] { titulo1 }, new[] { titulo2 } });
            //Assert: la tabla completa y el total
            Assert.Equal(expected, createReposicion.GetItems());
            Assert.True(createReposicion.TotalIs(63.54m));
        }

        // ---------- Paso 5-7: otro metodo de pago (GooglePay) ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_21_FlujoBasico_PagoConGooglePay()
        {
            //Arrange
            var expected = new ReposicionRecibo("Ana", "Perez Ruiz", "611222333", "GooglePay", "",
                DateOnly.FromDateTime(DateTime.Now), 31.72m, // Clean Code: 15,86 x 2 unidades
                new List<ReciboLibro> { new ReciboLibro("Clean Code", "Robert C. Martin", 2) });
            //Act
            GoToCreateReposicion("Clean Code");
            createReposicion.FillInReposicionInfo("Ana", "Perez", "Ruiz", "611222333", "GooglePay", "");
            createReposicion.PressReponerLibros();
            createReposicion.ConfirmDialog();
            //Assert
            Assert.Equal(expected, detailReposicion.GetRecibo());
        }

        // ---------- Limites del comentario (20 a 100 caracteres) ----------
        // valido = true: se llega al dialogo de confirmacion; false: el ValidationSummary lo rechaza
        [Theory]
        [InlineData(19, false)]
        [InlineData(20, true)]
        [InlineData(100, true)]
        [InlineData(101, false)]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_22_AF9_LimitesDelComentario(int longitud, bool valido)
        {
            //Arrange
            string comentario = new string('a', longitud);
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "Visa", comentario);
            createReposicion.PressReponerLibros();
            //Assert
            if (valido)
                Assert.True(createReposicion.CheckDialogText("¿Quieres continuar con la reposición"));
            else
                Assert.True(createReposicion.CheckValidationError("length"));
        }

        // ---------- FA0: no hay ningun libro con stock 0 ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_23_AF0_NoHayLibrosParaReponer()
        {
            //Arrange: todos los libros con stock
            ReposicionDbReset.ResetSinLibrosParaReponer();
            //Act
            InitialStepsForReponerLibros_UIT();
            //Assert: se avisa al usuario de que no hay libros para reponer
            Assert.True(listLibros.NoLibrosMessageShown());
        }

        // ---------- FA3: al quitar un libro del carrito el total se actualiza ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_24_AF3_TotalSeActualizaAlQuitarEnLaLista()
        {
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.SelectLibros(new[] { titulo1, titulo2 });
            listLibros.OpenCart();
            listLibros.RemoveLibroFromCart(titulo2);
            //Assert: solo queda Dune: 18,35 x 2 = 36,70
            Assert.True(listLibros.CartTotalIs(36.70m), "El total no se actualizo");
        }

        // ---------- FA3: lo mismo en la pantalla de datos ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_25_AF3_TotalSeActualizaAlQuitarEnElFormulario()
        {
            //Act
            GoToCreateReposicion(titulo1, titulo2);
            createReposicion.RemoveLibro(titulo2);
            //Assert
            Assert.True(createReposicion.TotalIs(36.70m), "El total no se actualizo");
            Assert.Equal(new List<ReposicionItemFila> { new ReposicionItemFila(titulo1, autor1, 18.35m, 2) },
                createReposicion.GetItems());
        }

        // ---------- FA5: modificar libros sin perder los datos ya escritos ----------
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_26_AF5_ModificarLibrosConservaDatos()
        {
            //Arrange: datos que se escriben antes de volver a la lista
            var expectedDatos = new DatosReposicion("Pedro", "Garcia", "Lopez", "600123456", "PayPal", comentarioValido);
            var expectedItems = new List<ReposicionItemFila> {
                new ReposicionItemFila(titulo1, autor1, 18.35m, 2),
                new ReposicionItemFila(titulo2, autor2, 13.42m, 2) };
            //Act
            GoToCreateReposicion(titulo1);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "PayPal", comentarioValido);
            createReposicion.PressModifyLibros();
            listLibros.SelectLibros(new[] { titulo2 });
            listLibros.PressReponer();
            createReposicion.CheckListOfReposicionItems(new List<string[]> { new[] { titulo1 }, new[] { titulo2 } });
            //Assert: datos del formulario y libros (ahora dos) conservados
            Assert.Equal(expectedDatos, createReposicion.GetDatos());
            Assert.Equal(expectedItems, createReposicion.GetItems());
        }
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC2_27_FiltrosAutoryGeneroCarrritoReponer()
        {
            //Arrange: datos que se escriben antes de volver a la lista
		    var expected = new ReposicionRecibo("Pedro", "García López", "600123456", "Visa", "",
            DateOnly.FromDateTime(DateTime.Now), 26.84m, // Clean Code: 15,86 x 2 unidades
            new List<ReciboLibro> { new ReciboLibro(titulo2, autor2, 2) });
            //Act
            InitialStepsForReponerLibros_UIT();
			listLibros.FilterLibros(autor1, "Todos"); // aqui he filtrao por autor, que es el paso 1
			listLibros.SelectLibros(new[] { titulo1 }); // aqui añado un libro, paso2 
			listLibros.FilterLibros("Todos", genero2); // aqui filtro por genero, paso 3
			listLibros.SelectLibros(new[] { titulo2 }); // aqui añado otro libor, paso 4
			listLibros.OpenCart(); // abro el carrito
			listLibros.RemoveLibroFromCart(titulo1); // elimino el primer libro añadido, paso 5
			Assert.True(listLibros.IsLibroNotInCart(titulo1)); // compruebo que el primero no esta y el otro si
			Assert.True(listLibros.IsLibroInCart(titulo2));
			listLibros.PressReponer(); // continuo con el flujo bascio para realizar un alquiler
			createReposicion.FillInReposicionInfo("Pedro", "García", "López", "600123456", "Visa", "");
			createReposicion.PressReponerLibros();
			Assert.True(createReposicion.CheckDialogText("¿Quieres continuar con la reposición"));
			createReposicion.ConfirmDialog();
			Assert.Equal(expected, detailReposicion.GetRecibo());
        }
    }
}
