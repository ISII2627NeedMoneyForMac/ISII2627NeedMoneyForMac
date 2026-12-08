using System;
using System.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit.Abstractions;

namespace AppForSEII.UIT.ComprarLibros {
    public class DetailCompra_PO : PageObject {

        private By _nombreApellidosBy = By.Id("NombreApellidos");
        private By _direccionBy = By.Id("Direccion");
        private By _telefonoBy = By.Id("Telefono");
        private By _metodoPagoBy = By.Id("MetodoPago");
        private By _codigoDescuentoBy = By.Id("CodigoDescuento");
        private By _fechaCompraBy = By.Id("FechaCompra");
        private By _precioTotalBy = By.Id("PrecioTotal");
        private By _filasLibrosBy = By.CssSelector("#LibrosComprados tbody tr");
        // cuando la compra no existe solo se pinta un <p> con el error
        private By _errorBy = By.CssSelector("p");

        public DetailCompra_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // selector por atributo: funciona aunque el título tenga espacios
        private static By ById(string id) =>
            By.CssSelector($"[id='{id.Replace("'", "\\'")}']");


        // lee el texto de un elemento y reintenta si la página se repinta mientras tanto
        private string ReadText(By by) {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException), typeof(NoSuchElementException));
            return wait.Until(d => {
                var el = d.FindElement(by);
                return el.Displayed ? el.Text : null;
            });
        }

        public void WaitForDetailLoaded() {
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(d => d.FindElements(_precioTotalBy).Count > 0
                    || d.FindElements(_errorBy).Any(p => p.Text.StartsWith("Error!")));
        }

        // navega directamente a la pantalla de detalle de una compra concreta
        public void GoToDetail(int compraId) {
            var baseUri = new Uri(_driver.Url);
            _driver.Navigate().GoToUrl(new Uri(baseUri, $"/compras/detailcompra?CompraID={compraId}"));
        }
        public string GetNombreApellidos() => ReadText(_nombreApellidosBy);
        public string GetDireccion()       => ReadText(_direccionBy);
        public string GetTelefono()        => ReadText(_telefonoBy);
        public string GetMetodoPago()      => ReadText(_metodoPagoBy);
        public string GetCodigoDescuento() => ReadText(_codigoDescuentoBy);
        public string GetFechaCompra()     => ReadText(_fechaCompraBy);
        public string GetPrecioTotal()     => ReadText(_precioTotalBy);

        public int GetNumberOfLibrosComprados() => _driver.FindElements(_filasLibrosBy).Count;

        public bool CheckLibroComprado(string titulo) =>
            _driver.FindElements(ById($"CompraItem_{titulo}")).Count > 0;

        // texto completo de la fila del libro (título, género, editorial, precio, cantidad)
        public string GetFilaLibro(string titulo) {
            By fila = ById($"CompraItem_{titulo}");
            WaitForBeingVisible(fila);
            return _driver.FindElement(fila).Text;
        }

        public string GetErrorText() {
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
         return wait.Until(d => d.FindElements(_errorBy)
                            .Select(p => p.Text)
                            .FirstOrDefault(t => t.StartsWith("Error!")));
        }

        public bool CheckDetailVisible() => _driver.FindElements(_precioTotalBy).Count > 0;

        // ---------- NUEVOS (para los tests del Post) ----------

        // cantidad (5.ª columna) del primer libro de la compra
        public string GetCantidadFirstRow() {
        By celda = By.CssSelector("#LibrosComprados tbody tr:nth-child(1) td:nth-child(5)");
        return ReadText(celda).Trim();
        }

        
        // true si el detalle muestra los datos que se escribieron en el formulario
        public bool CheckCompraDetail(string nombre, string apellidos, string direccion,
                                      string telefono, string metodoPago) {
            WaitForDetailLoaded();
            return GetNombreApellidos().Contains(nombre)
                && GetNombreApellidos().Contains(apellidos)
                && GetDireccion().Contains(direccion)
                && GetTelefono().Contains(telefono)
                && GetMetodoPago().Contains(metodoPago);
        }
    }
}