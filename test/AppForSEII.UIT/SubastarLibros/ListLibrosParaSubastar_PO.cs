namespace AppForSEII.UIT.SubastarLibros
{
    // Página /subastas/listlibrosparasubastar (pasos 2, 3 y 4 del CU 3)
    //
    // Qué método usar para cada paso del PDF:
    //   FB 2  (lista de libros)            -> WaitForLibrosCargados, CheckListOfLibros
    //   AF0   (no hay stock)               -> NoLibrosMessageShown
    //   AF1   (filtrar título/editorial)   -> FilterLibros, IsLibroInTable, CheckAllRowsContain
    //   FB 3  (añadir a la lista de pujas) -> AddLibro (tras filtrar) o SelectLibros (sin filtros)
    //   AF2   (precio de puja incorrecto)  -> OpenListaPujas, SetPrecioPuja, PressPujar
    //   AF3   (quitar de la lista)         -> OpenListaPujas, RemoveLibroFromListaPujas
    //   AF4   (lista de pujas vacía)       -> IsPujarDisabled
    //   FB 4  (botón Pujar)                -> PressPujar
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

        // ===================== FB 2 / AF0: lista de libros =====================

        // true si la tabla de libros llega a aparecer (la API ha devuelto algún libro)
        public bool WaitForLibrosCargados() => WaitUntilTrue(() => ExistsNow(_tableOfLibrosBy));

        // cada fila esperada: título, editorial, autor y tipo de libro
        // OJO: el tipo de libro de la BD se genera al azar; para comprobar solo que un libro
        // aparece tras filtrar es más cómodo IsLibroInTable
        public bool CheckListOfLibros(List<string[]> expectedLibros)
            => CheckTable(expectedLibros, _tableOfLibrosBy);

        // mensaje del flujo alternativo 0 (también aparece si ningún libro cumple los filtros)
        public bool NoLibrosMessageShown() => PageContainsText("No hay libros disponibles para subastar");

        // ===================== AF1: filtros =====================

        // titulo: "" = sin filtro de título; editorial: texto de la opción ("Todos" = sin filtro)
        // Ejemplos:
        //   FilterLibros("Cosmos", "Todos")    -> filtra solo por título
        //   FilterLibros("", "Minotauro")      -> filtra solo por editorial
        //   FilterLibros("Fund", "Planeta")    -> filtra por los dos a la vez
        public void FilterLibros(string titulo, string editorial)
        {
            TypeWhenReady(_filtroTituloBy, titulo);
            SelectWhenReady(_selectEditorialBy, editorial);
            ClickWhenReady(_searchLibrosBy);
            //we wait for 2 seconds till the table is reloaded as we have to wait for the API service to be called
            Thread.Sleep(2000);
        }

        // true si el libro aparece en la tabla con los filtros aplicados
        // (sirve para comprobar con Assert.True que el filtro devuelve ese libro)
        public bool IsLibroInTable(string titulo)
            => WaitUntilTrue(() => ExistsNow(ById($"libroToSubastar_{titulo}")));

        // true si hay filas y todas contienen el texto (p. ej. el nombre de la editorial filtrada)
        public bool CheckAllRowsContain(string texto)
            => WaitUntilTrue(() =>
            {
                var filas = _driver.FindElements(_filasLibrosBy);
                return filas.Count > 0 && filas.All(f => f.Text.Contains(texto));
            });

        // ===================== FB 3: añadir libros a la lista de pujas =====================

        // Añade un libro que YA se ve en la tabla, sin tocar los filtros.
        // Úsalo justo después de FilterLibros cuando el escenario dice
        // "filtra por ... y añade un libro de los que devuelva".
        public void AddLibro(string titulo)
        {
            ClickWhenReady(ById($"libroToSubastar_{titulo}"));
            // esperamos a que Blazor añada el libro a la lista de pujas antes de seguir
            WaitUntilTrue(() => ExistsNow(ById($"LibroSelected_{titulo}")));
        }

        // Añade varios libros SIN que importen los filtros: por cada título vuelve a filtrar
        // por ese título (y deja la editorial en "Todos"), así que BORRA cualquier filtro anterior.
        // Úsalo solo cuando el escenario no habla de filtros (es lo que hace GoToCreateSubasta).
        public void SelectLibros(params string[] titulos)
        {
            foreach (var titulo in titulos)
            {
                // como haría el cliente: filtramos por el título para que el libro quede en la primera
                // fila de la tabla (con ~390 libros, los de abajo no se pueden pulsar)
                FilterLibros(titulo, "Todos");
                AddLibro(titulo);
            }
        }

        // ===================== Lista de pujas (AF2, AF3, AF4) =====================

        // la lista de pujas está oculta hasta que se pulsa su botón
        // (hay que abrirla antes de SetPrecioPuja o RemoveLibroFromListaPujas)
        public void OpenListaPujas() => ClickWhenReady(_showListaPujasBy);

        public bool IsLibroInListaPujas(string titulo)
            => WaitUntilTrue(() => ExistsNow(ById($"LibroSelected_{titulo}")));

        public bool IsLibroNotInListaPujas(string titulo)
            => WaitUntilTrue(() => !ExistsNow(ById($"LibroSelected_{titulo}")));

        // texto del botón de la lista de pujas, p. ej. "Lista de pujas: 2,00 €"
        public string GetTextoListaPujas() => TextWhenReady(_showListaPujasBy);

        // AF2: la lista de pujas debe estar abierta (OpenListaPujas)
        public void SetPrecioPuja(string titulo, string precioPuja)
            => TypeWhenReady(ById($"precioPuja_{titulo}"), precioPuja);

        // AF3: la lista de pujas debe estar abierta (OpenListaPujas)
        public void RemoveLibroFromListaPujas(string titulo)
        {
            ClickWhenReady(ById($"removeLibro_{titulo}"));
            IsLibroNotInListaPujas(titulo);
        }

        // ===================== FB 4: botón Pujar =====================

        // AF4: sin libros en la lista de pujas el botón está deshabilitado
        public bool IsPujarDisabled() => WaitUntilTrue(() => !_driver.FindElement(_pujarBy).Enabled);

        // después de pulsarlo, en el test hay que llamar a createSubasta.WaitForCreateLoaded()
        public void PressPujar() => ClickWhenReady(_pujarBy);

        // AF2: tras el error de la puja se vuelve al paso 2 (esta misma página)
        public bool IsListLibrosPage()
            => WaitUntilTrue(() => _driver.Url.Contains("/subastas/listlibrosparasubastar", StringComparison.OrdinalIgnoreCase));
    }
}