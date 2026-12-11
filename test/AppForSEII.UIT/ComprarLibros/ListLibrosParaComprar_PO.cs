using System;
using System.Collections.Generic;
using System.Linq;

namespace AppForSEII.UIT.ComprarLibros {

    // PageObject de la pantalla "Select": lista de libros disponibles para comprar
    // (pasos 1 a 4 del flujo básico, AF0, AF1, AF2 y AF3).
    // Los ids están en ListLibrosParaComprar.razor.
    public class ListLibrosParaComprar_PO : PageObject {

        // ---------- Localizadores ----------
        private By _generoBy = By.Id("Genero");
        private By _precioMinBy = By.Id("PrecioMin");
        private By _precioMaxBy = By.Id("PrecioMax");
        private By _buscarBy = By.Id("BuscarLibros");
        // filas de la tabla; columnas: 1 título, 2 género, 3 editorial, 4 fecha de lanzamiento, 5 precio, 6 botón
        private By _filasBy = By.CssSelector("#TableOfLibros tbody tr");
        private By _comprarLibrosBy = By.Id("Comprar");
        private By _carritoBy = By.Id("showCompraCart");               // botón "Carrito de compra: X €"
        private By _librosSeleccionadosBy = By.Id("LibrosSeleccionados");
        private By _modalBodyBy = By.ClassName("modal-body");

        public ListLibrosParaComprar_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // ---------- Carga de la lista ----------

        // Espera (máximo 30 s) a que la tabla tenga libros. Si no aparece ninguno
        // lanza WebDriverTimeoutException (así se detecta el caso "no hay libros").
        public void WaitForLibrosLoaded() {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
            wait.Until(d => d.FindElements(_filasBy).Count > 0);
        }

        public int GetNumberOfLibros() => _driver.FindElements(_filasBy).Count;

        // ---------- Filtros (AF1) ----------

        private void ClickSearch() {
            WaitForBeingClickable(_buscarBy);
            _driver.FindElement(_buscarBy).Click();
            System.Threading.Thread.Sleep(2000);   // espera a que la API devuelva los libros
        }

        // Elige el primer género real de la lista (el índice 0 es "Todos"), busca
        // y devuelve el nombre del género elegido.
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

        // true si salió el diálogo de error (por ejemplo, precio mínimo mayor que el máximo)
        public bool CheckErrorDialogVisible() {
            try {
                WaitForBeingVisible(_modalBodyBy);
                return true;
            } catch (WebDriverTimeoutException) {
                return false;
            }
        }

        // ---------- Datos de la tabla ----------

        // Títulos de las columnas de la tabla
        public List<string> GetCabeceras() {
            WaitForBeingVisible(By.CssSelector("#TableOfLibros thead th"));
            return _driver.FindElements(By.CssSelector("#TableOfLibros thead th"))
                          .Select(th => th.Text.Trim()).ToList();
        }

        // Título del libro de la fila n (1 = primera fila)
        public string GetTituloLibroByPosition(int n) =>
            _driver.FindElement(By.CssSelector($"#TableOfLibros tbody tr:nth-child({n}) td:nth-child(1)")).Text;

        // Precio (columna 5) del libro de la fila n, como texto
        public string GetPrecioLibroByPosition(int n) =>
            _driver.FindElement(By.CssSelector($"#TableOfLibros tbody tr:nth-child({n}) td:nth-child(5)")).Text;

        // Precios (como texto) de todas las filas que se ven ahora mismo
        public List<string> GetPreciosDeLaTabla() =>
            _driver.FindElements(By.CssSelector("#TableOfLibros tbody tr td:nth-child(5)"))
                   .Select(td => td.Text).ToList();

        // Datos de la fila n: { título, género, editorial, precio }
        public string[] GetLibroByPosition(int n) {
            var celdas = _driver.FindElements(By.CssSelector($"#TableOfLibros tbody tr:nth-child({n}) td"));
            return new[] { celdas[0].Text, celdas[1].Text, celdas[2].Text, celdas[4].Text };
        }

        // ---------- Selección y carrito (pasos 3 y 4, AF2 y AF3) ----------

        // Pulsa el botón de la fila n para añadir ese libro al carrito
        public void SelectLibroByPosition(int n) {
            By boton = By.CssSelector($"#TableOfLibros tbody tr:nth-child({n}) button");
            WaitForBeingClickable(boton);
            _driver.FindElement(boton).Click();
            System.Threading.Thread.Sleep(300);    // Blazor repinta el contador y el carrito
        }

        // Texto "Libros seleccionados: N"
        public string GetLibrosSeleccionadosText() {
            WaitForBeingVisible(_librosSeleccionadosBy);
            return _driver.FindElement(_librosSeleccionadosBy).Text;
        }

        // Texto del botón del carrito ("Carrito de compra: X €")
        public string GetCarritoText() {
            WaitForBeingVisible(_carritoBy);
            return _driver.FindElement(_carritoBy).Text;
        }

        public void OpenCart() {
            WaitForBeingClickable(_carritoBy);
            _driver.FindElement(_carritoBy).Click();
        }

        // Dentro del carrito abierto: quita el libro con ese título
        public void RemoveLibroFromCart(string titulo) {
            By quitar = By.CssSelector($"[id='removeLibro_{titulo.Replace("'", "\\'")}']");
            WaitForBeingClickable(quitar);
            _driver.FindElement(quitar).Click();
            System.Threading.Thread.Sleep(500);
        }

        // true si el libro está en la lista del carrito
        public bool CheckLibroInCart(string titulo) =>
            _driver.FindElements(By.CssSelector($"[id='LibroSelected_{titulo.Replace("'", "\\'")}']")).Count > 0;

        // ---------- Botón "Comprar libros" (paso 4, AF2) ----------

        public bool CheckComprarLibrosDisabled() {
            WaitForBeingVisible(_comprarLibrosBy);
            return !_driver.FindElement(_comprarLibrosBy).Enabled;
        }

        public bool CheckComprarLibrosEnabled() {
            WaitForBeingVisible(_comprarLibrosBy);
            return _driver.FindElement(_comprarLibrosBy).Enabled;
        }

        public void ClickComprarLibros() {
            WaitForBeingClickable(_comprarLibrosBy);
            _driver.FindElement(_comprarLibrosBy).Click();
        }
    }
}