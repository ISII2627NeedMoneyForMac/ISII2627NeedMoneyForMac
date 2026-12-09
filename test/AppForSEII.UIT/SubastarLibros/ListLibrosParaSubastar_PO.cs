namespace AppForSEII.UIT.SubastarLibros
{
    // Página /subastas/listlibrosparasubastar (pasos 2, 3 y 4 del CU)
    public class ListLibrosParaSubastar_PO : SubastaPO_Base
    {
        private readonly By _filtroTituloBy = By.Id("filtroTitulo");
        private readonly By _selectEditorialBy = By.Id("selectEditorial");
        private readonly By _searchLibrosBy = By.Id("searchLibros");
        private readonly By _pujarBy = By.Id("Pujar");
        private readonly By _showListaPujasBy = By.Id("showSubastaCart");
        private readonly By _tableOfLibrosBy = By.Id("TableOfLibros");
        private readonly By _filasLibrosBy = By.CssSelector("#TableOfLibros tbody tr");

        public ListLibrosParaSubastar_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // true si la tabla de libros llega a aparecer (la API ha devuelto algún libro)
        public bool WaitForLibrosCargados() => WaitUntilTrue(() => ExistsNow(_tableOfLibrosBy));

        // titulo: "" = sin filtro; editorial: texto de la opción ("Todos" = sin filtro)
        public void FilterLibros(string titulo, string editorial)
        {
            TypeWhenReady(_filtroTituloBy, titulo);
            SelectWhenReady(_selectEditorialBy, editorial);
            ClickWhenReady(_searchLibrosBy);
            //we wait for 2 seconds till the table is reloaded as we have to wait for the API service to be called
            Thread.Sleep(2000);
        }

        // cada fila esperada: título, editorial, autor y tipo de libro
        public bool CheckListOfLibros(List<string[]> expectedLibros)
            => CheckTable(expectedLibros, _tableOfLibrosBy);

        // true si hay filas y todas contienen el texto
        public bool CheckAllRowsContain(string texto)
            => WaitUntilTrue(() =>
            {
                var filas = _driver.FindElements(_filasLibrosBy);
                return filas.Count > 0 && filas.All(f => f.Text.Contains(texto));
            });

        // mensaje del flujo alternativo 0 (también aparece si ningún libro cumple los filtros)
        public bool NoLibrosMessageShown() => PageContainsText("No hay libros disponibles para subastar");

                public void SelectLibros(params string[] titulos)
        {
            foreach (var titulo in titulos)
            {
                // como haría el cliente: filtramos por el título para que el libro quede en la primera
                // fila de la tabla (con ~390 libros, los de abajo no se pueden pulsar)
                FilterLibros(titulo, "Todos");
                ClickWhenReady(ById($"libroToSubastar_{titulo}"));
                // esperamos a que Blazor añada el libro a la lista de pujas antes de seguir
                WaitUntilTrue(() => ExistsNow(ById($"LibroSelected_{titulo}")));
            }
        }

        // la lista de pujas está oculta hasta que se pulsa su botón
        public void OpenListaPujas() => ClickWhenReady(_showListaPujasBy);

        public bool IsLibroInListaPujas(string titulo)
            => WaitUntilTrue(() => ExistsNow(ById($"LibroSelected_{titulo}")));

        public bool IsLibroNotInListaPujas(string titulo)
            => WaitUntilTrue(() => !ExistsNow(ById($"LibroSelected_{titulo}")));

        // el botón muestra "Lista de pujas: X €"
        public bool CheckPrecioListaPujas(string precio)
            => WaitUntilTrue(() => _driver.FindElement(_showListaPujasBy).Text.Contains(precio));

        // la lista de pujas debe estar abierta (OpenListaPujas)
        public void SetPrecioPuja(string titulo, string precioPuja)
            => TypeWhenReady(ById($"precioPuja_{titulo}"), precioPuja);

        // la lista de pujas debe estar abierta (OpenListaPujas)
        public void RemoveLibroFromListaPujas(string titulo)
        {
            ClickWhenReady(ById($"removeLibro_{titulo}"));
            IsLibroNotInListaPujas(titulo);
        }

        public bool IsPujarDisabled() => WaitUntilTrue(() => !_driver.FindElement(_pujarBy).Enabled);

        public void PressPujar() => ClickWhenReady(_pujarBy);

        public bool IsListLibrosPage()
            => WaitUntilTrue(() => _driver.Url.Contains("/subastas/listlibrosparasubastar", StringComparison.OrdinalIgnoreCase));
    }
}