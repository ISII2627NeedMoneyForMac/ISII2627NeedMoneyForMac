using System;
using System.Collections.Generic;
using System.Linq;

namespace AppForSEII.UIT.ComprarLibros {

    // Pruebas funcionales (Selenium) del Caso de Uso 1 "Comprar libros".
    // Los IDs de los tests (UC1_xx) coinciden con los del documento "TC - Comprar Libros".
    // Cada test usa los PageObject: ListLibrosParaComprar_PO (Select),
    // CreateCompra_PO (formulario de compra) y DetailCompra_PO (detalle).
    public class UCComprarLibros_UIT : UC_UIT {

        // ---------- Datos de prueba ----------
        // peter@uclm.es es el usuario con rol Customer (Cliente) en SeedData:
        // la precondición del caso de uso pide estar conectado como Cliente
        private const string usuario = "peter@uclm.es";
        private const string password = "OtherPass12$";

        // "Datos del comprador" que se escriben en el formulario
        private const string nombre = "Ana";
        private const string apellidos = "Pérez Gómez";
        private const string direccion = "Calle de la Universidad 1, Albacete, 02006";
        private const string telefono = "612345678";

        private ListLibrosParaComprar_PO listlibros;
        private CreateCompra_PO createcompra;
        private DetailCompra_PO detailcompra;

        // xUnit crea una instancia nueva por test: se abre un navegador limpio cada vez.
        public UCComprarLibros_UIT(ITestOutputHelper output) : base(output) {
            Initial_step_opening_the_web_page();
            listlibros = new ListLibrosParaComprar_PO(_driver, _output);
            createcompra = new CreateCompra_PO(_driver, _output);
            detailcompra = new DetailCompra_PO(_driver, _output);
        }

        // ================= PASOS COMUNES =================

        private void Precondition_perform_login() {
            Perform_login(usuario, password);
        }

        // Paso 1 del flujo básico: login como Cliente y "Comprar libros" en el menú.
        private void InitialStepsForComprarLibros_UIT() {
            Precondition_perform_login();
            System.Threading.Thread.Sleep(2000);    // Blazor repinta tras el login
            // Se busca y se pulsa en el mismo paso, reintentando si Blazor repinta el menú
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
            wait.Until(d => {
                var menu = d.FindElement(By.Id("ComprarLibros"));
                if (!menu.Displayed || !menu.Enabled) return false;
                menu.Click();
                return true;
            });
        }

        // Pasos 1 a 4: llega a la pantalla de compra con los "numLibros" primeros libros
        // de la lista en el carrito.
        private void GoToCreateCompra(int numLibros) {
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            for (int i = 1; i <= numLibros; i++) listlibros.SelectLibroByPosition(i);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();
        }

        // Datos de la fila "n" de la tabla de Select tal y como deben salir en el detalle:
        // { título, género, editorial, precio + " €", cantidad }
        private string[] LibroEsperado(int posicion, string cantidad) {
            string[] l = listlibros.GetLibroByPosition(posicion);   // título, género, editorial, precio
            return new[] { l[0], l[1], l[2], l[3] + " €", cantidad };
        }

        // Pasos 1 a 7: hace una compra completa y termina en la pantalla de detalle.
        private void RealizarCompra(int numLibros, string metodoPago, string codigoDescuento) {
            GoToCreateCompra(numLibros);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, metodoPago, codigoDescuento);
            createcompra.ConfirmCompra();           // "Confirmar compra" + OK del diálogo
            detailcompra.WaitForDetailLoaded();
        }

        // ================= SELECT (pasos 2 a 4, AF0, AF1, AF2) =================

        // AF2: sin ningún libro seleccionado, "Comprar libros" está desactivado.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_11_AF2_ningunLibroSeleccionado() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();

            //Assert
            Assert.True(listlibros.CheckComprarLibrosDisabled(), "El botón Comprar libros debería estar desactivado");
        }

        // AF1: filtrar por género; todas las filas deben ser de ese género.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_6_AF1_filtrarPorGenero() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            string genero = listlibros.FilterByFirstGenre();

            //Assert
            Assert.True(listlibros.CheckAllRowsContain(genero));
        }

        // AF1: un rango de precios que incluye todos los libros no filtra ninguno.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_7_AF1_filtrarPorPrecioConRangoAmplio() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            int todos = listlibros.GetNumberOfLibros();
            listlibros.FilterByPrice("0", "100000");

            //Assert
            Assert.Equal(todos, listlibros.GetNumberOfLibros());
        }

        // AF1: ningún libro cumple el filtro -> tabla vacía.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_9_AF1_ningunLibroCumpleElFiltro() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.FilterByPrice("100000", "200000");

            //Assert
            Assert.Equal(0, listlibros.GetNumberOfLibros());
        }

        // AF1 (extra): precio mínimo mayor que el máximo -> diálogo de error.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_10_AF1_rangoDePreciosErroneo() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.FilterByPrice("15", "5");

            //Assert
            Assert.True(listlibros.CheckErrorDialogVisible(), "Debería salir el diálogo de error");
        }

        // Paso 3: al seleccionar libros sube el contador y el carrito vale la suma de sus precios.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_8_seleccionarLibros_actualizaContadorYCarrito() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            decimal precio1 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(1));
            decimal precio2 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(2));
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);

            //Assert
            Assert.Contains("2", listlibros.GetLibrosSeleccionadosText());
            Assert.Equal(precio1 + precio2, DetailCompra_PO.ParsePrecio(listlibros.GetCarritoText()));
        }

        // Paso 4: "Comprar libros" lleva a la pantalla de compra.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_BF_comprarLibros_abreLaPantallaDeCompra() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(1);
            listlibros.ClickComprarLibros();
            System.Threading.Thread.Sleep(2000);

            //Assert
            Assert.Contains("/compras/createcompra", _driver.Url);
        }

        // Paso 5: la pantalla de compra muestra los libros seleccionados y el precio total.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_BF2_pantallaDeCompraMuestraLosLibrosYElPrecioTotal() {
            //Arrange
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            decimal precio1 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(1));
            decimal precio2 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(2));

            //Act
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();

            //Assert
            Assert.Equal(2, createcompra.GetNumberOfItems());
            Assert.Equal(precio1 + precio2, DetailCompra_PO.ParsePrecio(createcompra.GetPrecioTotalText()));
        }

        // AF3 (en Select): quitar un libro desde el carrito actualiza contador y precio total.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_12_AF3_quitarLibroDelCarrito() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            string titulo1 = listlibros.GetTituloLibroByPosition(1);
            decimal precio2 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(2));
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);
            listlibros.OpenCart();
            listlibros.RemoveLibroFromCart(titulo1);

            //Assert
            Assert.Contains("1", listlibros.GetLibrosSeleccionadosText());
            Assert.False(listlibros.CheckLibroInCart(titulo1));
            // el total pasa a ser solo el precio del segundo libro
            Assert.Equal(precio2, DetailCompra_PO.ParsePrecio(listlibros.GetCarritoText()));
        }

        // AF0: no hay libros con stock > 0.
        // Como en AppForMovies (UC2_17), este test se salta por defecto. Para ejecutarlo,
        // solo en la base de datos LOCAL:
        //  1) ejecutar dbo.Libros.Stock0.sql (pone el stock de todos los libros a 0),
        //  2) quitar el Skip y lanzar solo este test,
        //  3) ejecutar dbo.Libros.Stock100.sql (devuelve el stock a 100) y volver a poner el Skip.
        [Fact(Skip = "First change the stock of the books to 0 using script dbo.Libros.Stock0.sql")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_5_AF0_noHayLibrosDisponibles() {
            //Arrange
            bool hayLibros;

            //Act
            InitialStepsForComprarLibros_UIT();
            try {
                listlibros.WaitForLibrosLoaded();   // espera hasta 30 s a que aparezcan libros
                hayLibros = true;
            } catch (WebDriverTimeoutException) {
                hayLibros = false;                  // no aparecieron: es lo esperado
            }

            //Assert
            Assert.False(hayLibros, "No debería haber libros disponibles");
            Assert.True(listlibros.CheckComprarLibrosDisabled(), "El botón Comprar libros debería estar desactivado");
        }

        // ================= DETAILS (paso 7) =================

        // Paso 7: el detalle muestra los datos del cliente y el método de pago.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D1_detalleMuestraLosDatosDeLaCompra() {
            //Arrange

            //Act
            RealizarCompra(1, "Visa", "");

            //Assert
            var esperado = new DatosCompra($"{nombre} {apellidos}", direccion, telefono, "Visa");
            Assert.Equal(esperado, detailcompra.GetDatosCompra());
        }

        // Paso 7: el detalle muestra los dos libros elegidos (título, género, editorial,
        // precio y cantidad) y el precio total = suma de precio x cantidad.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D2_detalleMuestraLosLibrosYElPrecioTotal() {
            //Arrange
            InitialStepsForComprarLibros_UIT();
            listlibros.WaitForLibrosLoaded();
            var librosEsperados = new List<string[]> { LibroEsperado(1, "2"), LibroEsperado(2, "1") };
            decimal precio1 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(1));
            decimal precio2 = DetailCompra_PO.ParsePrecio(listlibros.GetPrecioLibroByPosition(2));

            //Act
            listlibros.SelectLibroByPosition(1);
            listlibros.SelectLibroByPosition(2);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "GooglePay", "");
            createcompra.SetCantidadFirstItem("2");
            createcompra.ConfirmCompra();

            //Assert
            var filas = detailcompra.GetFilasLibros();    // si falla, xUnit muestra las filas reales
            Assert.Equal(librosEsperados.Count, filas.Count);
            foreach (var libro in librosEsperados)        // cada libro esperado está, sin importar el orden
                Assert.Contains(filas, f => f.StartsWith(string.Join(" ", libro)));
            Assert.Equal(precio1 * 2 + precio2, DetailCompra_PO.ParsePrecio(detailcompra.GetPrecioTotal()));
        }

        // Paso 7: sin código de descuento la página escribe "Sin código".
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D3_compraSinCodigoDeDescuento() {
            //Arrange

            //Act
            RealizarCompra(1, "PayPal", "");

            //Assert
            Assert.Equal("Sin código", detailcompra.GetCodigoDescuento().Trim());
        }

        // Paso 7: el detalle muestra la fecha en la que se realizó la compra (hoy, hace instantes).
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D6_detalleMuestraLaFechaDeLaCompra() {
            //Arrange
            DateTime antes = DateTime.Now.AddMinutes(-1);   // margen: la hora se muestra sin milisegundos

            //Act
            RealizarCompra(1, "Visa", "");

            //Assert
            DateTime fecha = detailcompra.GetFechaCompra();
            Assert.InRange(fecha, antes, DateTime.Now.AddMinutes(1));
        }

        // Detalle de una compra que no existe -> mensaje de error.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_D4_compraQueNoExiste() {
            //Arrange

            //Act
            InitialStepsForComprarLibros_UIT();
            detailcompra.GoToDetail(999999);

            //Assert
            Assert.Contains("No existe ninguna compra con id=999999", detailcompra.GetErrorText());
        }

        // ================= POST / CREATE (pasos 5 y 6, AF3, AF4, AF5) =================

        // Flujo básico completo con cada método de pago (Visa, GooglePay y PayPal).
        [Theory]
        [InlineData("GooglePay")]
        [InlineData("Visa")]
        [InlineData("PayPal")]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_1_3_BF_compraConCadaMetodoDePago(string metodoPago) {
            //Arrange

            //Act
            RealizarCompra(1, metodoPago, "");

            //Assert
            var esperado = new DatosCompra($"{nombre} {apellidos}", direccion, telefono, metodoPago);
            Assert.Equal(esperado, detailcompra.GetDatosCompra());
        }

        // Flujo básico con código de descuento opcional (8 caracteres, válido).
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_4b_BF_compraConCodigoDeDescuento() {
            //Arrange

            //Act
            RealizarCompra(1, "Visa", "VERANO10");

            //Assert
            Assert.Contains("VERANO10", detailcompra.GetCodigoDescuento());
        }

        // Paso 5: se puede comprar más de una unidad de un libro.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_4_BF_compraConVariasUnidades() {
            //Arrange

            //Act
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "");
            createcompra.SetCantidadFirstItem("3");
            createcompra.ConfirmCompra();
            detailcompra.WaitForDetailLoaded();

            //Assert
            Assert.Equal("3", detailcompra.GetCantidadFirstRow());
        }

        // AF3 (en la pantalla de compra): quitar un libro baja el número de filas y el total.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_13_AF3_quitarLibroEnLaCompra() {
            //Arrange

            //Act
            GoToCreateCompra(2);
            decimal totalAntes = DetailCompra_PO.ParsePrecio(createcompra.GetPrecioTotalText());
            createcompra.RemoveFirstItem();

            //Assert
            Assert.Equal(1, createcompra.GetNumberOfItems());
            Assert.True(DetailCompra_PO.ParsePrecio(createcompra.GetPrecioTotalText()) < totalAntes);
        }

        // AF4: falta un dato obligatorio -> aviso de validación (el sistema vuelve al paso 5).
        // UC1_14 nombre, UC1_15 apellidos, UC1_16 dirección, UC1_17 teléfono.
        [Theory]
        [InlineData("", apellidos, direccion, telefono, "The Nombre field is required.")]          // UC1_14: falta el nombre
        [InlineData(nombre, "", direccion, telefono, "The Apellidos field is required.")]       // UC1_15: faltan los apellidos
        [InlineData(nombre, apellidos, "", telefono, "The Direccion field is required.")]       // UC1_16: falta la dirección
        [InlineData(nombre, apellidos, direccion, "", "The Telefono field is required.")]       // UC1_17: falta el teléfono
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_14_17_AF4_faltaUnDatoObligatorio(string n, string a, string d, string t, string mensajeEsperado) {
            //Arrange

            //Act
            GoToCreateCompra(1);
            createcompra.FillCompraForm(n, a, d, t, "Visa", "");
            createcompra.ClickSubmit();

            //Assert
            Assert.Equal(mensajeEsperado, createcompra.GetValidationText(), ignoreCase: true, ignoreLineEndingDifferences: true);
            Assert.Contains("/compras/createcompra", _driver.Url);   // sigue en el paso 5
        }

        // AF4: código de descuento fuera de 5-10 caracteres (3 y 11 caracteres).
        [Theory]
        [InlineData("AB1")]             // UC1_18: demasiado corto
        [InlineData("ABCDEFGHIJK")]     // UC1_18b: demasiado largo
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_18_AF4_codigoDeDescuentoFueraDeRango(string codigo) {
            //Arrange

            //Act
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", codigo);
            createcompra.ClickSubmit();

            //Assert
            Assert.Equal("El código de descuento debe tener entre 5 y 10 caracteres",
                         createcompra.GetValidationText(), ignoreCase: true, ignoreLineEndingDifferences: true);
            Assert.Contains("/compras/createcompra", _driver.Url);
        }

        // AF4: cantidad de un libro no válida (0) -> mensaje y no se compra.
        // El caso de uso dice "valor mayor que 1"; se interpreta como "mayor o igual que 1"
        // (mínimo 1 unidad), igual que la validación de CompraItemDTO. Con 1 las demás pruebas compran bien.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_20_AF4_cantidadNoValida() {
            //Arrange

            //Act
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "");
            createcompra.SetCantidadFirstItem("0");
            createcompra.ClickSubmit();

            //Assert
            Assert.Equal("La cantidad de cada libro debe ser al menos 1", createcompra.GetMessageError(), ignoreCase: true);
            Assert.Contains("/compras/createcompra", _driver.Url);
        }

        // AF5: "Modificar libros" vuelve al paso 2 sin perder lo escrito; al volver
        // a comprar siguen todos los datos y hay un libro más.
        [Fact]
        [Trait("LevelTesting", "Funcional Testing")]
        public void UC1_19_AF5_modificarLibrosConservaLosDatos() {
            //Arrange

            //Act
            GoToCreateCompra(1);
            createcompra.FillCompraForm(nombre, apellidos, direccion, telefono, "Visa", "VERANO10");
            createcompra.ClickModifyLibros();
            listlibros.WaitForLibrosLoaded();
            listlibros.SelectLibroByPosition(2);
            listlibros.ClickComprarLibros();
            createcompra.WaitForCreateLoaded();

            //Assert
            Assert.Equal(2, createcompra.GetNumberOfItems());
            var esperado = new DatosFormulario(nombre, apellidos, direccion, telefono, "VERANO10");
            Assert.Equal(esperado, createcompra.GetDatosFormulario());
        }
    }
}