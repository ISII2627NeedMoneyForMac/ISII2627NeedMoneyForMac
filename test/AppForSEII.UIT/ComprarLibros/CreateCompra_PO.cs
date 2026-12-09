namespace AppForSEII.UIT.ComprarLibros {
    public class CreateCompra_PO : PageObject {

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
        private By _filasBy = By.CssSelector("#TableOfCompraItems tbody tr");
        private By _quitarPrimeroBy = By.CssSelector("#TableOfCompraItems tbody tr:nth-child(1) button");
        private By _cantidadPrimeroBy = By.CssSelector("#TableOfCompraItems tbody tr:nth-child(1) input");

        public CreateCompra_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        private void Write(By by, string text) {
            _driver.FindElement(by).Clear();
            _driver.FindElement(by).SendKeys(text);
        }

        public void WaitForCreateLoaded() => WaitForBeingVisible(_nombreBy);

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

        public void ClickSubmit() {
            WaitForBeingClickable(_submitBy);
            _driver.FindElement(_submitBy).Click();
        }

        // pulsa "Confirmar compra" y acepta el diálogo de confirmación
        public void ConfirmCompra() {
            ClickSubmit();
            PressOkModalDialog();
        }

        // true si aparece el resumen de errores de validación del formulario
        public bool CheckValidationErrorVisible() {
            try {
                WaitForBeingVisible(_validationErrorBy);
                return true;
            } catch (WebDriverTimeoutException) {
                return false;
            }
        }

        public int GetNumberOfItems() => _driver.FindElements(_filasBy).Count;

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

        public void ClickModifyLibros() {
            WaitForBeingClickable(_modifyLibrosBy);
            _driver.FindElement(_modifyLibrosBy).Click();
        }

        public string GetNombreValue() => _driver.FindElement(_nombreBy).GetAttribute("value") ?? "";
    }
}