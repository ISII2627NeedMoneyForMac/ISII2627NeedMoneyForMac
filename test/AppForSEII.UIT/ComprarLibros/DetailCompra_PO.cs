using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit.Abstractions;

namespace AppForSEII.UIT.ComprarLibros {

    // Datos del comprador tal y como los muestra el detalle. Es un "record": dos objetos
    // DatosCompra son iguales si TODOS sus campos son iguales, así que Assert.Equal
    // compara el objeto entero.
    public record DatosCompra(string NombreApellidos, string Direccion, string Telefono, string MetodoPago);

    // PageObject de la pantalla de DETALLE de la compra (/compras/detailcompra).
    // Es lo último que ve el cliente (paso 7 del flujo básico): datos del comprador,
    // fecha, método de pago, código de descuento, libros comprados y precio total.
    public class DetailCompra_PO : PageObject {

        // Localizadores (los ids están en DetailCompra.razor)
        private By _nombreApellidosBy = By.Id("NombreApellidos");
        private By _direccionBy = By.Id("Direccion");
        private By _telefonoBy = By.Id("Telefono");
        private By _metodoPagoBy = By.Id("MetodoPago");
        private By _codigoDescuentoBy = By.Id("CodigoDescuento");
        private By _fechaCompraBy = By.Id("FechaCompra");
        private By _precioTotalBy = By.Id("PrecioTotal");
        // tabla de libros comprados: columnas = título, género, editorial, precio, cantidad
        // cuando la compra no existe la página solo pinta un <p> con el mensaje de error
        private By _errorBy = By.CssSelector("p");

        public DetailCompra_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Lee el texto de un elemento. Blazor repinta la página mientras carga y puede
        // dejar el elemento "obsoleto" (Stale); por eso se reintenta hasta 30 s.
        // (Es el único método que no tiene equivalente en los PageObject de la profesora:
        // sin él, los tests de Details fallaban con StaleElementReferenceException.)
        private string ReadText(By by) {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException), typeof(NoSuchElementException));
            return wait.Until(d => {
                var el = d.FindElement(by);
                return el.Displayed ? el.Text : null;   // null = "todavía no", sigue esperando
            });
        }

        // Convierte un texto con un precio ("12,50 €" o "12.5 €") en decimal.
        // Se queda solo con cifras, coma y punto, y cambia la coma por punto.
        // Vale para precios de menos de 1000 € (sin separador de miles).
        public static decimal ParsePrecio(string texto) {
            string numero = new string(texto.Where(c => char.IsDigit(c) || c == ',' || c == '.').ToArray());
            return decimal.Parse(numero.Replace(',', '.'), CultureInfo.InvariantCulture);
        }

        // Espera a que cargue el detalle (aparece el precio total) o el mensaje "Error!".
        public void WaitForDetailLoaded() {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
            wait.Until(d => d.FindElements(_precioTotalBy).Count > 0
                         || d.FindElements(_errorBy).Any(p => p.Text.StartsWith("Error!")));
        }

        // Navega directamente al detalle de una compra concreta
        // (sirve para probar una compra que no existe).
        public void GoToDetail(int compraId) {
            var baseUri = new Uri(_driver.Url);
            _driver.Navigate().GoToUrl(new Uri(baseUri, $"/compras/detailcompra?CompraID={compraId}"));
        }

        // Datos de la compra
        public string GetCodigoDescuento() => ReadText(_codigoDescuentoBy);   // "Sin código" si no hay
        public string GetPrecioTotal()     => ReadText(_precioTotalBy);

        // Fecha de la compra tal y como la pinta DetailCompra.razor: dd/MM/yyyy HH:mm:ss
        public DateTime GetFechaCompra() =>
            DateTime.ParseExact(ReadText(_fechaCompraBy).Trim(), "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

        // Cantidad (columna 5) del primer libro de la compra
        public string GetCantidadFirstRow() =>
            ReadText(By.CssSelector("#LibrosComprados tbody tr:nth-child(1) td:nth-child(5)")).Trim();

        // Objeto con los datos del comprador que muestra el detalle
        public DatosCompra GetDatosCompra() {
            WaitForDetailLoaded();
            return new DatosCompra(ReadText(_nombreApellidosBy), ReadText(_direccionBy),
                                   ReadText(_telefonoBy), ReadText(_metodoPagoBy));
        }

        // Texto de cada fila de la tabla de libros comprados (título, género, editorial, precio, cantidad)
        public List<string> GetFilasLibros() {
            WaitForDetailLoaded();
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
            return wait.Until(d => d.FindElements(By.CssSelector("#LibrosComprados tbody tr"))
                                    .Select(f => f.Text.Trim()).ToList());
        }

        // Devuelve el mensaje "Error! ..." cuando la compra no existe.
        public string GetErrorText() {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
            return wait.Until(d => d.FindElements(_errorBy)
                                    .Select(p => p.Text)
                                    .FirstOrDefault(t => t.StartsWith("Error!")));
        }
    }
}