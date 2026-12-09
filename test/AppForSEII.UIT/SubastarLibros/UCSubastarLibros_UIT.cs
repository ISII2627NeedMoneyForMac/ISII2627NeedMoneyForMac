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

        private const string nombre = "Pedro";
        private const string apellidos = "García López";
        private const string telefono = "600123456";
        private const string descripcion = "Libros en muy buen estado, sin subrayar";
        private const string confirmacion = "¿Quieres continuar con la subasta";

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

        // la web muestra los precios con ToString("N2") en la cultura de la máquina ("25,00")
        private static string Precio(decimal precio) => precio.ToString("N2");

        [Theory]
        [InlineData("Visa")]
        [InlineData("GooglePay")]
        [InlineData("PayPal")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_1_2_3_FB_subastarConCadaMetodoDePago(string metodoPago)
        {
            GoToCreateSubasta(titulo1, titulo2);
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, metodoPago, descripcion);
            createSubasta.SetPrecioPuja(titulo1, "25");
            createSubasta.SetPrecioPuja(titulo2, "30");
            createSubasta.PressConfirmarPujas();
            Assert.True(createSubasta.CheckDialogText(confirmacion));
            createSubasta.ConfirmDialog();

            Assert.True(detailSubasta.CheckSubastaInfo(nombre, apellidos, telefono, metodoPago));
            Assert.True(detailSubasta.CheckFechaSubasta(DateTime.Now));
            Assert.True(detailSubasta.CheckPrecioSubasta(Precio(55) + " €"));
            Assert.True(detailSubasta.CheckLibrosSubastados(new List<string[]> {
                new string[] { titulo1, autor1, Precio(25) + " €", descripcion },
                new string[] { titulo2, autor2, Precio(30) + " €", descripcion } }));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_4_FB_subastarSinDescripcion()
        {
            GoToCreateSubasta("Drácula");
            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "GooglePay", "");
            createSubasta.SetPrecioPuja("Drácula", "12");
            createSubasta.PressConfirmarPujas();
            createSubasta.ConfirmDialog();

            Assert.True(detailSubasta.CheckSubastaInfo(nombre, apellidos, telefono, "GooglePay"));
            Assert.True(detailSubasta.CheckLibrosSubastados(new List<string[]> {
                new string[] { "Drácula", "Bram Stoker", Precio(12) + " €" } }));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_5_FB_pujarMuestraLosLibrosSeleccionados()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.SelectLibros(titulo1, titulo2);
            Assert.True(listLibros.IsLibroInListaPujas(titulo1));
            Assert.True(listLibros.IsLibroInListaPujas(titulo2));
            Assert.True(listLibros.CheckPrecioListaPujas(Precio(2)));   // cada puja empieza en 1 €

            listLibros.PressPujar();
            createSubasta.WaitForCreateLoaded();
            Assert.True(createSubasta.CheckListOfSubastaItems(new List<string[]> {
                new string[] { titulo1, autor1, editorial1 },
                new string[] { titulo2, autor2, editorial2 } }));
            Assert.True(createSubasta.CheckPrecioTotal(Precio(2)));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_6_AF0_libroSinStockNoSePuedeSubastar()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("Dune", "Todos");
            Assert.True(listLibros.NoLibrosMessageShown());
        }

        // OJO: ejecutar antes dbo.Libros.Stock0.sql y después restaurar con dbo.Libros.Stock10.sql
        [Fact(Skip = "Ejecutar con dbo.Libros.Stock0.sql aplicado")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_7_AF0_noHayLibrosDisponibles()
        {
            Perform_login("peter@uclm.es", "OtherPass12$");
            listLibros.ClickWhenReady(By.Id("SubastarLibros"));
            Assert.False(listLibros.WaitForLibrosCargados());
            Assert.True(listLibros.NoLibrosMessageShown());
            Assert.True(listLibros.IsPujarDisabled());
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
                new string[] { titulo, editorial, autor, tipoLibro } }));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_10_AF1_ningunLibroCumpleLosFiltros()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("Fahrenheit", editorial1);   // Fahrenheit 451 no es de Planeta
            Assert.True(listLibros.NoLibrosMessageShown());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_11_AF1_filtrarSoloPorEditorial()
        {
            InitialStepsForSubastarLibros_UIT();
            listLibros.FilterLibros("", "Alianza");
            Assert.True(listLibros.CheckAllRowsContain("Alianza"));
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

            Assert.True(listLibros.CheckDialogText("El precio de la puja debe ser un número entero mayor que 0"));
            listLibros.PressDialogOk();
            Assert.True(listLibros.IsListLibrosPage());   // se vuelve al paso 2
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC3_14_AF3_quitarLibroEnElFormulario()
        {
            GoToCreateSubasta(titulo1, titulo2);
            createSubasta.RemoveLibro(titulo2);

            Assert.True(createSubasta.CheckListOfSubastaItems(new List<string[]> {
                new string[] { titulo1, autor1, editorial1 } }));
            Assert.True(createSubasta.CheckPrecioTotal(Precio(1)));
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
                new string[] { titulo1, autor1, editorial1 } }));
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

            Assert.True(createSubasta.NoLibrosMessageShown());
            Assert.True(createSubasta.CheckDialogText("Error! Debes incluir al menos un libro en la subasta"));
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
                Assert.True(createSubasta.CheckDialogText(confirmacion));
                createSubasta.ConfirmDialog();
            }
            Assert.True(createSubasta.CheckDialogText(expectedError), $"Error esperado: {expectedError}");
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
            Assert.True(createSubasta.IsDialogClosed());

            createSubasta.FillInSubastaInfo(nombre, apellidos, telefono, "PayPal", descripcion);
            createSubasta.PressConfirmarPujas();
            createSubasta.ConfirmDialog();

            Assert.True(detailSubasta.CheckSubastaInfo(nombre, apellidos, telefono, "PayPal"));
            Assert.True(detailSubasta.CheckLibrosSubastados(new List<string[]> {
                new string[] { titulo1, autor1, Precio(20) + " €", descripcion } }));
        }
    }
}
