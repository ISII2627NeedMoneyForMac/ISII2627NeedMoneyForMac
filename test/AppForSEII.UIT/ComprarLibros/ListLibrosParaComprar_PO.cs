// Mantén aquí los using que ya tenías arriba (PageObject, etc.)
using System;
using System.Linq;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit.Abstractions;

namespace AppForSEII.UIT.ComprarLibros {
    public class ListLibrosParaComprar_PO : PageObject {

        private By _generoBy = By.Id("Genero");
        private By _precioMinBy = By.Id("PrecioMin");
        private By _precioMaxBy = By.Id("PrecioMax");
        private By _buscarBy = By.Id("BuscarLibros");
        private By _filasBy = By.CssSelector("#TableOfLibros tbody tr");
        private By _comprarLibrosBy = By.Id("Comprar");
        private By _modalBodyBy = By.ClassName("modal-body");

        private By _seleccionadosBy = By.Id("LibrosSeleccionados");
        private By _carritoBy = By.Id("showCompraCart");

        public ListLibrosParaComprar_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // espera (máximo 30 s) a que la tabla tenga libros
        public void WaitForLibrosLoaded() {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.Until(d => d.FindElements(_filasBy).Count > 0);
        }

        // espera a que la pantalla termine de cargar aunque no haya libros:
        // el botón Comprar es visible y el número de filas no cambia durante 1,5 s
        public void WaitForLibrosListStable() {
            WaitForBeingVisible(_comprarLibrosBy);
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            int anterior = -1;
            int lecturasIguales = 0;
            wait.Until(d => {
                int actual = d.FindElements(_filasBy).Count;
                lecturasIguales = (actual == anterior) ? lecturasIguales + 1 : 0;
                anterior = actual;
                return lecturasIguales >= 3;
            });
        }

        public int GetNumberOfLibros() => _driver.FindElements(_filasBy).Count;

        private void ClickSearch() {
            WaitForBeingClickable(_buscarBy);
            _driver.FindElement(_buscarBy).Click();
            System.Threading.Thread.Sleep(2000);   // espera a que la API devuelva los libros
        }

        // elige el primer género real de la lista, busca y devuelve su nombre
        public string FilterByFirstGenre() {
            WaitForBeingVisible(_generoBy);
            var select = new SelectElement(_driver.FindElement(_generoBy));
            select.SelectByIndex(1);
            string genero = select.SelectedOption.Text;
            ClickSearch();
            return genero;
        }

        public void FilterByPrice(string precioMin, string precioMax) {
            WaitForBeingVisible(_precioMinBy);
            _driver.FindElement(_precioMinBy).Clear();
            _driver.FindElement(_precioMinBy).SendKeys(precioMin);
            _driver.FindElement(_precioMaxBy).Clear();
            _driver.FindElement(_precioMaxBy).SendKeys(precioMax);
            ClickSearch();
        }

        // true si hay filas y todas contienen el texto
        public bool CheckAllRowsContain(string texto) {
            var filas = _driver.FindElements(_filasBy);
            return filas.Count > 0 && filas.All(f => f.Text.Contains(texto));
        }

        public bool CheckComprarLibrosDisabled() {
            WaitForBeingVisible(_comprarLibrosBy);
            return !_driver.FindElement(_comprarLibrosBy).Enabled;
        }

        public bool CheckComprarLibrosEnabled() {
            WaitForBeingVisible(_comprarLibrosBy);
            return _driver.FindElement(_comprarLibrosBy).Enabled;
        }

        public bool CheckErrorDialogVisible() {
            try {
                WaitForBeingVisible(_modalBodyBy);
                return true;
            } catch (WebDriverTimeoutException) {
                return false;
            }
        }

        public string GetErrorDialogText() {
            WaitForBeingVisible(_modalBodyBy);
            return _driver.FindElement(_modalBodyBy).Text;
        }

        // pulsa el botón de la fila número "posicion" (1 = primera)
        public void SelectLibroByPosition(int posicion) {
            By botonFila = By.CssSelector($"#TableOfLibros tbody tr:nth-child({posicion}) button");
            WaitForBeingClickable(botonFila);
            _driver.FindElement(botonFila).Click();
            System.Threading.Thread.Sleep(500);   // deja que se repinte el carrito
        }

        public string GetLibrosSeleccionadosText() {
            WaitForBeingVisible(_seleccionadosBy);
            return _driver.FindElement(_seleccionadosBy).Text;
        }

        // número que muestra el contador de libros seleccionados (sea cual sea el texto que lo rodea)
        public int GetNumberOfLibrosSeleccionados() {
            Match m = Regex.Match(GetLibrosSeleccionadosText(), @"\d+");
            return m.Success ? int.Parse(m.Value) : 0;
        }

        public string GetCarritoText() {
            WaitForBeingVisible(_carritoBy);
            return _driver.FindElement(_carritoBy).Text;
        }

        public void ClickComprarLibros() {
            WaitForBeingClickable(_comprarLibrosBy);
            _driver.FindElement(_comprarLibrosBy).Click();
        }

        // espera (máximo 30 s) a que la URL contenga el texto, sin distinguir mayúsculas
        public void WaitForUrlContains(string fragmento) {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.Until(d => d.Url.Contains(fragmento, StringComparison.OrdinalIgnoreCase));
        }

        // título del libro que está en la fila "posicion" de la tabla
        public string GetTituloLibroByPosition(int posicion) {
            By tituloFila = By.CssSelector($"#TableOfLibros tbody tr:nth-child({posicion}) td:nth-child(1)");
            WaitForBeingVisible(tituloFila);
            return _driver.FindElement(tituloFila).Text;
        }

        // el carrito está oculto hasta que se pulsa su botón
        public void OpenCart() {
            WaitForBeingClickable(_carritoBy);
            _driver.FindElement(_carritoBy).Click();
            System.Threading.Thread.Sleep(500);
        }

        // selector por atributo: funciona aunque el título tenga espacios
        private static By ById(string id) =>
            By.CssSelector($"[id='{id.Replace("'", "\\'")}']");

        public void RemoveLibroFromCart(string titulo) {
            By quitar = ById($"removeLibro_{titulo}");
            WaitForBeingClickable(quitar);
            _driver.FindElement(quitar).Click();
            System.Threading.Thread.Sleep(500);
        }

        public bool CheckLibroInCart(string titulo) =>
            _driver.FindElements(ById($"LibroSelected_{titulo}")).Count > 0;
    }
}