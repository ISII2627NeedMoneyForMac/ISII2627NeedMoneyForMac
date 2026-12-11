using System.Collections.Generic;
using System.Linq;

namespace AppForSEII.UIT.ComprarLibros {

    // Datos escritos en el formulario de compra. Es un "record": dos objetos con los
    // mismos valores son iguales, así el test compara el objeto entero con Assert.Equal.
    public record DatosFormulario(string Nombre, string Apellidos, string Direccion,
                                  string Telefono, string CodigoDescuento);

    // PageObject de la pantalla de COMPRA (/compras/createcompra): resumen de los libros
    // elegidos, datos del comprador, método de pago y código de descuento (paso 5 y 6,
    // AF3, AF4 y AF5). Los ids están en CreateCompra.razor.
    public class CreateCompra_PO : PageObject {

        // ---------- Localizadores ----------
        private By _nombreBy = By.Id("Nombre");
        private By _apellidosBy = By.Id("Apellidos");
        private By _direccionBy = By.Id("Direccion");
        private By _telefonoBy = By.Id("Telefono");
        private By _metodoPagoBy = By.Id("MetodoPago");
        private By _codigoDescuentoBy = By.Id("CodigoDescuento");
        private By _submitBy = By.Id("Submit");
        private By _modifyLibrosBy = By.Id("ModifyLibros");
        private By _precioTotalBy = By.Id("PrecioTotalCompra");
        private By _validationErrorBy = By.Id("ValidationError");
        private By _messageErrorBy = By.Id("MessageError");
        // tabla de la compra; columnas: título, género, editorial, precio, cantidad, botón quitar
        private By _filasBy = By.CssSelector("#TableOfCompraItems tbody tr");
        private By _quitarPrimeroBy = By.CssSelector("#TableOfCompraItems tbody tr:nth-child(1) button");
        private By _cantidadPrimeroBy = By.CssSelector("#TableOfCompraItems tbody tr:nth-child(1) input");

        public CreateCompra_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Borra el campo y escribe el texto
        private void Write(By by, string text) {
            _driver.FindElement(by).Clear();
            _driver.FindElement(by).SendKeys(text);
        }

        public void WaitForCreateLoaded() => WaitForBeingVisible(_nombreBy);

        // ---------- Formulario ----------

        public void FillCompraForm(string nombre, string apellidos, string direccion,
                                   string telefono, string metodoPago, string codigoDescuento) {
            WaitForCreateLoaded();
            Write(_nombreBy, nombre);
            Write(_apellidosBy, apellidos);
            Write(_direccionBy, direccion);
            Write(_telefonoBy, telefono);
            new SelectElement(_driver.FindElement(_metodoPagoBy)).SelectByText(metodoPago);
            Write(_codigoDescuentoBy, codigoDescuento);
        }

        // Datos que hay ahora mismo escritos en el formulario
        public DatosFormulario GetDatosFormulario() {
            string Valor(By campo) => _driver.FindElement(campo).GetAttribute("value") ?? "";
            return new DatosFormulario(Valor(_nombreBy), Valor(_apellidosBy), Valor(_direccionBy),
                                       Valor(_telefonoBy), Valor(_codigoDescuentoBy));
        }

        public void ClickSubmit() {
            WaitForBeingClickable(_submitBy);
            _driver.FindElement(_submitBy).Click();
        }

        // Pulsa "Confirmar compra" y acepta el diálogo de confirmación
        public void ConfirmCompra() {
            ClickSubmit();
            PressOkModalDialog();
        }

        public void ClickModifyLibros() {
            WaitForBeingClickable(_modifyLibrosBy);
            _driver.FindElement(_modifyLibrosBy).Click();
        }

        // ---------- Errores ----------

        // true si aparece el resumen de errores de validación del formulario
        public bool CheckValidationErrorVisible() {
            try {
                WaitForBeingVisible(_validationErrorBy);
                return true;
            } catch (WebDriverTimeoutException) {
                return false;
            }
        }

        // Mensaje de error (por ejemplo "La cantidad de cada libro debe ser al menos 1")
        public string GetMessageError() {
            WaitForBeingVisible(_messageErrorBy);
            return _driver.FindElement(_messageErrorBy).Text;
        }

        // ---------- Libros de la compra ----------

        public int GetNumberOfItems() => _driver.FindElements(_filasBy).Count;

        // Títulos de las columnas de la tabla de libros
        public List<string> GetCabeceras() {
            WaitForBeingVisible(By.CssSelector("#TableOfCompraItems thead th"));
            return _driver.FindElements(By.CssSelector("#TableOfCompraItems thead th"))
                          .Select(th => th.Text.Trim()).ToList();
        }

        public string GetPrecioTotalText() {
            WaitForBeingVisible(_precioTotalBy);
            return _driver.FindElement(_precioTotalBy).Text;
        }

        public void RemoveFirstItem() {
            WaitForBeingClickable(_quitarPrimeroBy);
            _driver.FindElement(_quitarPrimeroBy).Click();
            System.Threading.Thread.Sleep(500);
        }

        public void SetCantidadFirstItem(string cantidad) {
            WaitForBeingClickable(_cantidadPrimeroBy);
            var input = _driver.FindElement(_cantidadPrimeroBy);
            input.SendKeys(Keys.Control + "a");
            input.SendKeys(cantidad);
            input.SendKeys(Keys.Tab);   // el cambio se guarda al salir del campo
            System.Threading.Thread.Sleep(500);
        }
    }
}