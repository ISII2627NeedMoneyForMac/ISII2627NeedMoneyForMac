using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // CU 2: Como cliente quiero reponer libros
    // Datos de partida: BD recien sembrada (todos los libros con Stock = 0).
    // Antes de repetir los tests que terminan una reposicion, ejecutar dbo.Libros.Stock0.sql
    public class UCReponerLibros_UIT : UC_UIT
    {
        private readonly ListLibrosParaReponer_PO listLibros;
        private readonly CreateReposicion_PO createReposicion;
        private readonly DetailReposicion_PO detailReposicion;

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

        private const string comentarioValido = "Reposicion urgente para la tienda";

        public UCReponerLibros_UIT(ITestOutputHelper output) : base(output)
        {
            ReposicionDbReset.Reset();
            Initial_step_opening_the_web_page();
            listLibros = new ListLibrosParaReponer_PO(_driver, _output);
            createReposicion = new CreateReposicion_PO(_driver, _output);
            detailReposicion = new DetailReposicion_PO(_driver, _output);
        }

        private void InitialStepsForReponerLibros_UIT()
        {
            Perform_login("peter@uclm.es", "OtherPass12$");
            listLibros.ClickWhenReady(By.Id("CreateReposicion"));
        }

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
            //Arrange
            var todos = new List<string[]> {
                new[] { titulo1, autor1, genero1 }, new[] { titulo2, autor2, genero2 },
                new[] { titulo3, autor3, genero3 }, new[] { "Clean Code", "Robert C. Martin", "Informática" },
                new[] { titulo4, autor4, genero4 } };
            //Act
            InitialStepsForReponerLibros_UIT();
            listLibros.FilterLibros(autor, genero);
            //Assert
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
            //Arrange
            var expectedItems = new List<string[]> { new[] { titulo4, autor4, "2" } };
            //Act
            GoToCreateReposicion(titulo4);
            createReposicion.FillInReposicionInfo("Pedro", "Garcia", "Lopez", "600123456", "PayPal", comentarioValido);
            createReposicion.PressReponerLibros();
            createReposicion.CheckDialogText("¿Quieres continuar con la reposición");
            createReposicion.ConfirmDialog();
            //Assert
            Assert.True(detailReposicion.CheckReposicionInfo("Pedro", "Garcia Lopez", "600123456", "PayPal"));
            Assert.True(detailReposicion.CheckComentario(comentarioValido));
            Assert.True(detailReposicion.CheckLibrosRepuestos(expectedItems));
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
            //Assert
            Assert.True(detailReposicion.CheckReposicionInfo("Pedro", "Garcia Lopez", "600123456", "Visa"));
            Assert.True(detailReposicion.CheckLibrosRepuestos(new List<string[]> { new[] { titulo3, autor3, "2" } }));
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
            //Assert: precio 18,35 x 5 = 91,75 (coma o punto segun cultura)
            Assert.True(listLibros.CartTotalContains("91,75", "91.75"), "Total del carrito incorrecto");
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
    }
}