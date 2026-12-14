namespace AppForSEII.UIT.SubastarLibros
{
    // CU 3: Subastar libros. Precondición: conectado como Cliente (peter@uclm.es).
    // Datos de partida: BD sembrada con SeedData (Dune con stock 0). Subastar no cambia el stock.
    public class UCSubastarLibros_UIT : UC_UIT
    {
        private readonly ListLibrosParaSubastar_PO listLibros;
        private readonly CreateSubasta_PO createSubasta;
        private readonly DetailSubasta_PO detailSubasta;

        private const string titulo1 = "Cosmos";
        private const string editorial1 = "Planeta";
        private const string autor1 = "Carl Sagan";

        private const string titulo2 = "Fahrenheit 451";
        private const string editorial2 = "Minotauro";
        private const string autor2 = "Ray Bradbury";

        // tercer libro (otra editorial), por si el escenario pide más libros o filtrar por otra editorial
        private const string titulo3 = "Drácula";
        private const string editorial3 = "Alianza";
        private const string autor3 = "Bram Stoker";

        private const string tituloprueba = "Así habló Zaratustra";
        private const string editorialprueba = "Alianza";
        private const string autorprueba = "Friedrich Nietzsche";

        private const string nombre = "Pedro";
        private const string apellidos = "García López";
        private const string telefono = "600123456";
        private const string descripcion = "Libros en muy buen estado, sin subrayar";
        // títulos de los diálogos de Dialog.razor y mensaje completo del de confirmación
        private const string tituloConfirmacion = "Subasta de libros";
        private const string confirmacion = "¿Quieres continuar con la subasta de los libros seleccionados?";

        public UCSubastarLibros_UIT(ITestOutputHelper output) : base(output)
        {
            Initial_step_opening_the_web_page();
            listLibros = new ListLibrosParaSubastar_PO(_driver, _output);
            createSubasta = new CreateSubasta_PO(_driver, _output);
            detailSubasta = new DetailSubasta_PO(_driver, _output);
        }

        private void InitialStepsForSubastarLibros_UIT()
        {
            Perform_login("peter@uclm.es", "OtherPass12$");
            listLibros.ClickWhenReady(By.Id("SubastarLibros"));
            listLibros.WaitForLibrosCargados();
        }

        // llega al formulario de la subasta con los libros indicados en la lista de pujas
        private void GoToCreateSubasta(params string[] titulos)
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.SelectLibros(titulos);
            listLibros.PressPujar();
            createSubasta.WaitForCreateLoaded();
        }

        // FB pasos 5 y 6 + confirmación: rellena el formulario, pone la puja de cada libro y confirma.
        // Es el "continúa hasta el final del Flujo Básico" de los escenarios. Ejemplo:
        //   CompletarSubasta("Visa", descripcion, (titulo1, 25), (titulo2, 30));
        // desc = "" -> sin descripción (es opcional)
        private void CompletarSubasta(string metodoPago, string desc, params (string Titulo, int Puja)[] pujas)
        {
            createSubasta.WaitForCreateLoaded();
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, metodoPago, desc);
            foreach (var p in pujas)
                createSubasta.SetPrecioPuja(p.Titulo, p.Puja.ToString());
            createSubasta.PressConfirmarPujas();
            Assert.Equal(confirmacion, createSubasta.GetDialogText(tituloConfirmacion));
            createSubasta.ConfirmDialog();
        }

        // FB paso 7: resumen que esperamos ver. Indica solo los libros que deben QUEDAR en la subasta
        // con su puja: el total (suma de pujas) y el orden por título los calcula el método. Ejemplo:
        //   ResumenEsperado("Visa", descripcion, (titulo2, autor2, 30));
        private static ResumenSubasta ResumenEsperado(string metodoPago, string desc,
            params (string Titulo, string Autor, int Puja)[] libros)
            => new ResumenSubasta(nombre, apellidos, telefono, metodoPago, Hoy,
                Precio(libros.Sum(l => l.Puja)) + " €",
                libros.OrderBy(l => l.Titulo)
                      .Select(l => new LibroSubastado(l.Titulo, l.Autor, Precio(l.Puja) + " €", desc))
                      .ToList());

        // la web muestra los precios con ToString("N2") en la cultura de la máquina ("25,00")
        private static string Precio(decimal precio) => precio.ToString("N2");

        // la fecha de la subasta la pone la API: debe ser la de hoy
        private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Now);

        [Theory]
        [InlineData("Visa")]
        [InlineData("GooglePay")]
        [InlineData("PayPal")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_1_2_3_FB_subastarConCadaMetodoDePago(string metodoPago)
        {
            //Arrange: resumen completo que esperamos ver (libros ordenados por título)
            var expected = new ResumenSubasta(nombre, apellidos, telefono, metodoPago, Hoy, Precio(55) + " €",
                new List<LibroSubastado> {
                    new LibroSubastado(titulo1, autor1, Precio(25) + " €", descripcion),
                    new LibroSubastado(titulo2, autor2, Precio(30) + " €", descripcion) });

            //Act
            GoToCreateSubasta(titulo1, titulo2);
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, metodoPago, descripcion);
            createSubasta.SetPrecioPuja(titulo1, "25");
            createSubasta.SetPrecioPuja(titulo2, "30");
            createSubasta.PressConfirmarPujas();
            Assert.Equal(confirmacion, createSubasta.GetDialogText(tituloConfirmacion));
            createSubasta.ConfirmDialog();

            //Assert: el resumen que muestra la web es igual al esperado
            Assert.Equal(expected, detailSubasta.GetResumen());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_4_FB_subastarSinDescripcion()
        {
            //Arrange: sin descripción la columna Descripción sale vacía
            var expected = new ResumenSubasta(nombre, apellidos, telefono, "GooglePay", Hoy, Precio(12) + " €",
                new List<LibroSubastado> { new LibroSubastado("Drácula", "Bram Stoker", Precio(12) + " €", "") });

            //Act
            GoToCreateSubasta("Drácula");
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "GooglePay", "");
            createSubasta.SetPrecioPuja("Drácula", "12");
            createSubasta.PressConfirmarPujas();
            createSubasta.ConfirmDialog();

            //Assert
            Assert.Equal(expected, detailSubasta.GetResumen());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_5_FB_pujarMuestraLosLibrosSeleccionados()
        {
            //Act
            InitialStepsForSubastarLibros_UIT();
            listLibros.SelectLibros(titulo1, titulo2);

            //Assert (paso 3): los dos libros están en la lista de pujas y cada puja empieza en 1 €
            Assert.True(listLibros.IsLibroInListaPujas(titulo1), $"{titulo1} debería estar en la lista de pujas");
            Assert.True(listLibros.IsLibroInListaPujas(titulo2), $"{titulo2} debería estar en la lista de pujas");
            Assert.Equal($"Lista de pujas: {Precio(2)} €", listLibros.GetTextoListaPujas());

            //Act (paso 4)
            listLibros.PressPujar();
            createSubasta.WaitForCreateLoaded();

            //Assert (paso 5): el formulario muestra título, autor y editorial de cada libro
            Assert.True(createSubasta.CheckListOfSubastaItems(new List<string[]> {
                new string[] { titulo1, autor1, editorial1 },
                new string[] { titulo2, autor2, editorial2 } }),
                "Error: los libros del formulario no son los esperados");
            Assert.Equal(Precio(2), createSubasta.GetPrecioTotal());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_6_AF0_libroSinStockNoSePuedeSubastar()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("Dune", "Todos");
            Assert.True(listLibros.NoLibrosMessageShown(), "Dune no tiene stock: debería salir el mensaje de no hay libros");
        }

        // OJO: ejecutar antes dbo.Libros.Stock0.sql y después restaurar con dbo.Libros.Stock10.sql
        [Fact(Skip = "Ejecutar con dbo.Libros.Stock0.sql aplicado")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_7_AF0_noHayLibrosDisponibles()
        {
            Perform_login("peter@uclm.es", "OtherPass12$");
            listLibros.ClickWhenReady(By.Id("SubastarLibros"));
            Assert.False(listLibros.WaitForLibrosCargados(), "No debería cargarse ningún libro");
            Assert.True(listLibros.NoLibrosMessageShown(), "Debería salir el mensaje de no hay libros");
            Assert.True(listLibros.IsPujarDisabled(), "Pujar debería estar deshabilitado");
        }

        [Theory]
        [InlineData(titulo1, "Todos", titulo1, editorial1, autor1, "Digital")]
        [InlineData("Fahrenheit", editorial2, titulo2, editorial2, autor2, "Físico")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_8_9_AF1_filtrarPorTituloYEditorial(string filtroTitulo, string filtroEditorial,
            string titulo, string editorial, string autor, string tipoLibro)
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros(filtroTitulo, filtroEditorial);
            Assert.True(listLibros.CheckListOfLibros(new List<string[]> {
                new string[] { titulo, editorial, autor, tipoLibro } }),
                $"Error: con los filtros '{filtroTitulo}' / '{filtroEditorial}' solo debería salir {titulo}");
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_10_AF1_ningunLibroCumpleLosFiltros()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("Fahrenheit", editorial1);   // Fahrenheit 451 no es de Planeta
            Assert.True(listLibros.NoLibrosMessageShown(), "Ningún libro cumple los filtros: debería salir el mensaje");
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_11_AF1_filtrarSoloPorEditorial()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("", "Alianza");
            Assert.True(listLibros.CheckAllRowsContain("Alianza"), "Todas las filas deberían ser de la editorial Alianza");
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_12_13_AF2_precioPujaIncorrecto(string precioPuja)
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.SelectLibros(titulo1);
            listLibros.OpenListaPujas();
            listLibros.SetPrecioPuja(titulo1, precioPuja);
            listLibros.PressPujar();

            Assert.Equal("El precio de la puja debe ser un número entero mayor que 0", listLibros.GetDialogText());
            listLibros.PressDialogOk();
            Assert.True(listLibros.IsListLibrosPage(), "Debería volver al paso 2 (lista de libros)");
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_14_AF3_quitarLibroEnElFormulario()
        {
            GoToCreateSubasta(titulo1, titulo2);
            createSubasta.RemoveLibro(titulo2);

            Assert.True(createSubasta.CheckListOfSubastaItems(new List<string[]> {
                new string[] { titulo1, autor1, editorial1 } }),
                $"Error: tras quitar {titulo2} solo debería quedar {titulo1}");
            Assert.Equal(Precio(1), createSubasta.GetPrecioTotal());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_15_AF3_modificarLibrosDesdeElFormulario()
        {
            GoToCreateSubasta(titulo1, titulo2);
            createSubasta.PressModifyLibros();
            listLibros.WaitForLibrosCargados();
            listLibros.OpenListaPujas();
            listLibros.RemoveLibroFromListaPujas(titulo2);
            listLibros.PressPujar();
            createSubasta.WaitForCreateLoaded();

            Assert.True(createSubasta.CheckListOfSubastaItems(new List<string[]> {
                new string[] { titulo1, autor1, editorial1 } }),
                $"Error: tras modificar la lista de pujas solo debería quedar {titulo1}");
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_16_AF4_listaDePujasVacia_PujarNoDisponible()
        {
            InitialStepsForSubastarLibros_UIT();
            Assert.True(listLibros.IsPujarDisabled(), "Sin libros, Pujar debería estar deshabilitado");

            listLibros.SelectLibros(titulo1);
            listLibros.OpenListaPujas();
            listLibros.RemoveLibroFromListaPujas(titulo1);
            Assert.True(listLibros.IsPujarDisabled(), "Tras quitar el libro, Pujar debería estar deshabilitado");
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_17_AF4_quitarTodosLosLibrosEnElFormulario()
        {
            GoToCreateSubasta(titulo1);
            createSubasta.RemoveLibro(titulo1);
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "Visa", "");
            createSubasta.PressConfirmarPujas();

            Assert.True(createSubasta.NoLibrosMessageShown(), "Debería salir el mensaje de que no hay libros");
            Assert.Equal("Error! Debes incluir al menos un libro en la subasta", createSubasta.GetDialogText());
        }

        // viaApi = true: la página deja continuar y es la API la que rechaza el dato al confirmar
        [Theory]
        [InlineData("", apellidos, telefono, false, "Error! Faltan datos obligatorios por rellenar")]
        [InlineData(nombre, "", telefono, false, "Error! Faltan datos obligatorios por rellenar")]
        [InlineData(nombre, apellidos, "abc", true, "The Telefono field is not a valid phone number.")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_18_19_20_AF5_errorEnDatosObligatorios(string n, string a, string t,
            bool viaApi, string expectedError)
        {
            GoToCreateSubasta(titulo1);
            createSubasta.FillInSubastaInfo(n, a, t, "Visa", "");
            createSubasta.PressConfirmarPujas();
            if (viaApi)
            {
                Assert.Equal(confirmacion, createSubasta.GetDialogText(tituloConfirmacion));
                createSubasta.ConfirmDialog();
            }
            Assert.Equal(expectedError, createSubasta.GetDialogText());
        }

        public static IEnumerable<object[]> TestCasesFor_UC3_21_22_23_AF5()
        {
            string errorDescripcion = "The field Descripcion must be a string with a minimum length of 20 and a maximum length of 100.";
            return new List<object[]> {
                new object[] { "", "", "The Telefono field is required." },
                new object[] { telefono, "Muy corta", errorDescripcion },
                new object[] { telefono, new string('a', 101), errorDescripcion },
            };
        }

        [Theory]
        [MemberData(nameof(TestCasesFor_UC3_21_22_23_AF5))]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_21_22_23_AF5_errorDeValidacion(string t, string desc, string expectedError)
        {
            GoToCreateSubasta(titulo1);
            createSubasta.FillInSubastaInfo(nombre, apellidos, t, "Visa", desc);
            createSubasta.PressConfirmarPujas();
            Assert.Equal(expectedError, createSubasta.ReturnValidationError(), ignoreCase: true);
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_24_AF6_modificarDatosAntesDeConfirmar()
        {
            GoToCreateSubasta(titulo1);
            createSubasta.FillInSubastaInfo("Pdero", apellidos, telefono, "Visa", "");
            createSubasta.SetPrecioPuja(titulo1, "20");
            createSubasta.PressConfirmarPujas();
            createSubasta.CancelDialog();   // "Don't Save": se vuelve al paso 5 para corregir los datos
            Assert.True(createSubasta.IsDialogClosed(), "El diálogo de confirmación debería cerrarse");

            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "PayPal", descripcion);
            createSubasta.PressConfirmarPujas();
            createSubasta.ConfirmDialog();

            //Assert: el resumen tiene los datos corregidos (nombre y método de pago) y la puja de 20 €
            var expected = new ResumenSubasta(nombre, apellidos, telefono, "PayPal", Hoy, Precio(20) + " €",
                new List<LibroSubastado> { new LibroSubastado(titulo1, autor1, Precio(20) + " €", descripcion) });
            Assert.Equal(expected, detailSubasta.GetResumen());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void testexamen()
        {
            
            var expected = ResumenEsperado("Visa", descripcion, (tituloprueba, autorprueba, 25)); //Definimos la subasta esperada

            InitialStepsForSubastarLibros_UIT();  //Logueamos y nos dirigimos a la lista de libros a subastar
            listLibros.FilterLibros(titulo1, "Todos");   //Filtro por titulo
            listLibros.AddLibro(titulo1);   //Añado libro
            listLibros.FilterLibros("", editorialprueba);   //Filtro por editorial
            listLibros.AddLibro(tituloprueba);  //Añado libro
            listLibros.PressPujar();    //Pulso pujar
            createSubasta.WaitForCreateLoaded();    //Espero
            createSubasta.RemoveLibro(titulo1);     //Quito el primer libro
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "Visa", descripcion); //Añado los datos de la subasta
            createSubasta.SetPrecioPuja(tituloprueba, "25");  //Añado la puja
            createSubasta.PressConfirmarPujas();    //Confirmo la puja
            createSubasta.ConfirmDialog();      //Confirmo el dialogo

            Assert.Equal(expected, detailSubasta.GetResumen());   //Comparo la subasta esperada con la creada

        }
    }
}