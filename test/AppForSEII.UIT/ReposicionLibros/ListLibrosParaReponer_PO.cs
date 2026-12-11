using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // PageObject de la pantalla "Seleccionar libros para reponer" (/reposiciones/listlibrosparareponer).
    // Contiene los filtros, la tabla de libros, el carrito de reposicion y el boton "Reponer libros".
    public class ListLibrosParaReponer_PO : ReposicionPO_Base
    {
        // Ids de los elementos de ListLibrosParaReponer.razor
        private readonly By _selectAutor = By.Id("selectAutor");
        private readonly By _selectGenero = By.Id("selectGenero");
        private readonly By _search = By.Id("searchLibros");
        private readonly By _reponer = By.Id("Reponer");
        private readonly By _showCart = By.Id("showReposicionCart");
        private readonly By _tableLibros = By.Id("TableOfLibros");

        public ListLibrosParaReponer_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Filtra la lista. autor / genero: texto de la opcion ("Todos" para no filtrar)
        public void FilterLibros(string autor, string genero)
        {
            SelectWhenReady(_selectAutor, autor);
            SelectWhenReady(_selectGenero, genero);
            ClickWhenReady(_search);
        }

        // Comprueba el principio de cada fila (titulo, autor, genero). Se evitan fecha y precio
        // porque su formato depende de la cultura del servidor.
        public bool CheckListOfLibros(List<string[]> expectedLibros)
            => CheckTable(expectedLibros, _tableLibros);

        // Espera a que la tabla tenga al menos "min" filas y devuelve cuantas tiene
        public int CountLibros(int min) => CountRowsAtLeast(_tableLibros, min);

        // Lee la fila de un libro de la tabla (titulo, autor, genero, fecha de lanzamiento y precio de reposicion)
        // y la devuelve como un objeto, para compararlo entero con Assert.Equal.
        public LibroFila GetLibroFila(string titulo)
            => Retry(() =>
            {
                var celdas = _driver.FindElement(By.Id("LibroData_" + titulo)).FindElements(By.TagName("td"));
                return new LibroFila(celdas[0].Text, celdas[1].Text, celdas[2].Text,
                    DateOnly.Parse(celdas[3].Text), ParseDecimal(celdas[4].Text));
            })!;

        // Mensaje que sale cuando el filtro no devuelve ningun libro
        public bool NoLibrosMessageShown()
            => PageContainsText("No hay libros disponibles para reponer");

        // Pulsa "Añadir" en cada libro indicado (el id del boton lleva el titulo del libro)
        public void SelectLibros(IEnumerable<string> titulos)
        {
            foreach (var t in titulos)
                ClickWhenReady(By.Id("libroToRepone_" + t));
        }

        // Abre el carrito de reposicion
        public void OpenCart() => ClickWhenReady(_showCart);

        // Quita un libro del carrito
        public void RemoveLibroFromCart(string titulo) => ClickWhenReady(By.Id("removeLibro_" + titulo));

        // Cambia la cantidad de un libro del carrito (Tab para que Blazor actualice el valor)
        public void SetCantidad(string titulo, int cantidad)
            => TypeWhenReady(By.Id("cantidad_" + titulo), cantidad.ToString(), tab: true);

        // true si el libro esta (o aparece enseguida) en el carrito
        public bool IsLibroInCart(string titulo)
            => WaitUntilTrue(() => ExistsNow(By.Id("LibroSelected_" + titulo)));

        // true si el libro no esta (o desaparece enseguida) del carrito
        public bool IsLibroNotInCart(string titulo)
            => WaitUntilTrue(() => !ExistsNow(By.Id("LibroSelected_" + titulo)));

        // Comprueba el precio total del carrito (suma de precio x cantidad de los libros). Se compara como numero
        // para no depender de la cultura (coma o punto decimal) y se espera a que el carrito se actualice.
        public bool CartTotalIs(decimal expected)
            => WaitUntilTrue(() => ParseDecimal(_driver.FindElement(_showCart).Text) == expected);

        // true si el boton "Reponer libros" esta deshabilitado
        public bool IsReponerDisabled()
            => WaitUntilTrue(() => !_driver.FindElement(_reponer).Enabled);

        // Pulsa "Reponer libros" para pasar a la pantalla de datos
        public void PressReponer() => ClickWhenReady(_reponer);

        // Comprueba el texto del dialogo de error (por ejemplo, cantidad menor que 2)
        public bool CheckDialogError(string expected) => DialogContains(expected);
    }
}
