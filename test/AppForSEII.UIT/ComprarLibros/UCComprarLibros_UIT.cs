namespace AppForSEII.UIT.ComprarLibros {
    public class UCComprarLibros_UIT : UC_UIT {

        private const string password = "Password1234%";

        private const string nombre = "Ana";
        private const string apellidos = "Pérez Gómez";
        private const string direccion = "Calle de la Universidad 1, Albacete, 02006";
        private const string telefono = "612345678";

        private ListLibrosParaComprar_PO listlibros;
        private CreateCompra_PO createcompra;
        private DetailCompra_PO detailcompra;

        public UCComprarLibros_UIT(ITestOutputHelper output) : base(output) {
            Initial_step_opening_the_web_page();
            listlibros = new ListLibrosParaComprar_PO(_driver, _output);
            createcompra = new CreateCompra_PO(_driver, _output);
            detailcompra = new DetailCompra_PO(_driver, _output);
        }

        // ---------- pasos comunes ----------

        private void InitialStepsForComprarLibros_UIT() {
            Perform_login("elena@uclm.es", password);
            System.Threading.Thread.Sleep(2000);
            listlibros.WaitForBeingClickable(By.Id("ComprarLibros"));
            _driver.FindElement(By.Id("ComprarLibros")).Click();
        }

        // llega a la pantalla de compra con "numLibros" libros en el carrito
        private void GoToCreateCompra(int numLibros) {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            for (int i = 1; i <= numLibros; i++) listlibros.SelectLibroByPosition(i);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();
        }

        // hace una compra completa y termina en la pantalla de detalle
        private void RealizarCompra(int numLibros, string metodoPago, string codigoDescuento) {
            GoToCreateCompra(numLibros);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, metodoPago, codigoDescuento);
            createcompra.ConfirmCompra();
            detailcompra.WaitForDetailLoaded();
        }

        // ---------- SELECT ----------

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_11_AF2_ningunLibroSeleccionado() {
            InitialStepsForComprarLibros_UIT();
            Assert.True(listlibros.CheckComprarLibrosDisabled());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_6_AF1_filtrarPorGenero() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            string genero = listlibros.FilterByFirstGenre();
            Assert.True(listlibros.CheckAllRowsContain(genero));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_7_AF1_filtrarPorPrecioConRangoAmplio() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            int todos = listlibros.GetNumberOfLibros();
            listlibros.FilterByPrice("0", "100000");
            Assert.Equal(todos, listlibros.GetNumberOfLibros());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_9_AF1_ningunLibroCumpleElFiltro() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.FilterByPrice("100000", "200000");
            Assert.Equal(0, listlibros.GetNumberOfLibros());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_10_AF1_rangoDePreciosErroneo() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.FilterByPrice("15", "5");
            Assert.True(listlibros.CheckErrorDialogVisible());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_2_seleccionarLibros_actualizaContadorYCarrito() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);
            Assert.Contains("2", listlibros.GetLibrosSeleccionadosText());
            Assert.DoesNotContain("0,00", listlibros.GetCarritoText());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_11b_conLibroSeleccionado_comprarLibrosEstaActivo() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(1);
            Assert.True(listlibros.CheckComprarLibrosEnabled());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_BF_comprarLibros_abreLaPantallaDeCompra() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(1);
            listlibros.ClickComprarLibros();
            System.Threading.Thread.Sleep(2000);
            Assert.Contains("/compras/createcompra", _driver.Url);
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_12_AF3_quitarLibroDelCarrito() {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            string titulo1 = listlibros.GetTituloLibroByPosition(1);
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);
            string carritoAntes = listlibros.GetCarritoText();

            listlibros.OpenCart();
            listlibros.RemoveLibroFromCart(titulo1);

            Assert.Contains("1", listlibros.GetLibrosSeleccionadosText());
            Assert.False(listlibros.CheckLibroInCart(titulo1));
            Assert.NotEqual(carritoAntes, listlibros.GetCarritoText());
        }

        // OJO: necesita el stock de todos los libros a 0 (script dbo.Libros.Stock0.sql).
        // Ejecútalo solo con --filter "FullyQualifiedName~UC1_5" y después restaura el stock.
        [Fact(Skip = "Ejecutar con dbo.Libros.Stock0.sql aplicado")]
        [Trait("LevelTesting", "Funcional Testing")]
       public void UC1_5_AF0_noHayLibrosDisponibles() {
            InitialStepsForComprarLibros_UIT();
            bool hayLibros;
            try {
                listlibros.WaitForLibrosLoaded();   // espera hasta 30 s a que aparezcan libros
                hayLibros = true;
            } catch (WebDriverTimeoutException) {
                hayLibros = false;
            }
            Assert.False(hayLibros);
            Assert.True(listlibros.CheckComprarLibrosDisabled());
        }


        // ---------- DETAILS ----------

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D1_detalleMuestraLosDatosDeLaCompra() {
            RealizarCompra(1, "Visa", "");
            Assert.True(detailcompra.CheckCompraDetail(nombre, apellidos, direccion, telefono, "Visa"));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D2_detalleMuestraTantosLibrosComoSeleccionados() {
            RealizarCompra(2, "GooglePay", "");
            Assert.Equal(2, detailcompra.GetNumberOfLibrosComprados());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D3_compraSinCodigoDeDescuento() {
            RealizarCompra(1, "PayPal", "");
            Assert.Equal("Sin código", detailcompra.GetCodigoDescuento().Trim());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D4_compraQueNoExiste() {
            InitialStepsForComprarLibros_UIT();
            detailcompra.GoToDetail(999999);
            Assert.Contains("No existe ninguna compra con id=999999", detailcompra.GetErrorText());
        }

        // ---------- POST (CREATE) ----------

        [Theory]
        [InlineData("GooglePay")]
        [InlineData("Visa")]
        [InlineData("PayPal")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_1_3_BF_compraConCadaMetodoDePago(string metodoPago) {
            RealizarCompra(1, metodoPago, "");
            Assert.True(detailcompra.CheckCompraDetail(nombre, apellidos, direccion, telefono, metodoPago));
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_2_BF_compraConCodigoDeDescuento() {
            RealizarCompra(2, "GooglePay", "VERANO10");
            Assert.Contains("VERANO10", detailcompra.GetCodigoDescuento());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_4_BF_compraConVariasUnidades() {
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "");
            createcompra.SetCantidadFirstItem("3");
            createcompra.ConfirmCompra();
            detailcompra.WaitForDetailLoaded();
            Assert.Equal("3", detailcompra.GetCantidadFirstRow());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_13_AF3_quitarLibroEnLaCompra() {
            GoToCreateCompra(2);
            string totalAntes = createcompra.GetPrecioTotalText();
            createcompra.RemoveFirstItem();
            Assert.Equal(1, createcompra.GetNumberOfItems());
            Assert.NotEqual(totalAntes, createcompra.GetPrecioTotalText());
        }

        [Theory]
        [InlineData("", apellidos, direccion, telefono)]     // UC1_14: falta el nombre
        [InlineData(nombre, "", direccion, telefono)]        // UC1_15: faltan los apellidos
        [InlineData(nombre, apellidos, "", telefono)]        // UC1_16: falta la dirección
        [InlineData(nombre, apellidos, direccion, "")]       // UC1_17: falta el teléfono
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_14_17_AF4_faltaUnDatoObligatorio(string n, string a, string d, string t) {
            GoToCreateCompra(1);
            createcompra.FillCompraForm(n, a, d, t, "Visa", "");
            createcompra.ClickSubmit();
            Assert.True(createcompra.CheckValidationErrorVisible());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_18_AF4_codigoDeDescuentoDemasiadoCorto() {
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "AB1");
            createcompra.ClickSubmit();
            Assert.True(createcompra.CheckValidationErrorVisible());
        }

        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_19_AF5_modificarLibrosConservaLosDatos() {
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "");
            createcompra.ClickModifyLibros();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(2);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();
            Assert.Equal(2, createcompra.GetNumberOfItems());
            Assert.Equal(nombre, createcompra.GetNombreValue());
        }
    }
}