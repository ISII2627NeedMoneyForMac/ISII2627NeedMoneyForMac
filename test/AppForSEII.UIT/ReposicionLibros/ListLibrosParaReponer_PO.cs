using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    public class ListLibrosParaReponer_PO : ReposicionPO_Base
    {
        private readonly By _selectAutor = By.Id("selectAutor");
        private readonly By _selectGenero = By.Id("selectGenero");
        private readonly By _search = By.Id("searchLibros");
        private readonly By _reponer = By.Id("Reponer");
        private readonly By _showCart = By.Id("showReposicionCart");
        private readonly By _tableLibros = By.Id("TableOfLibros");

        public ListLibrosParaReponer_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // autor / genero: texto de la opcion ("Todos" para no filtrar)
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

        public int CountLibros(int min) => CountRowsAtLeast(_tableLibros, min);

        public bool NoLibrosMessageShown()
            => PageContainsText("No hay libros disponibles para reponer");

        public void SelectLibros(IEnumerable<string> titulos)
        {
            foreach (var t in titulos)
                ClickWhenReady(By.Id("libroToRepone_" + t));
        }

        public void OpenCart() => ClickWhenReady(_showCart);

        public void RemoveLibroFromCart(string titulo) => ClickWhenReady(By.Id("removeLibro_" + titulo));

        public void SetCantidad(string titulo, int cantidad)
            => TypeWhenReady(By.Id("cantidad_" + titulo), cantidad.ToString(), tab: true);

        public bool IsLibroInCart(string titulo)
            => WaitUntilTrue(() => ExistsNow(By.Id("LibroSelected_" + titulo)));

        public bool IsLibroNotInCart(string titulo)
            => WaitUntilTrue(() => !ExistsNow(By.Id("LibroSelected_" + titulo)));

        public bool CartTotalContains(params string[] posibles)
            => WaitUntilTrue(() =>
            {
                string t = _driver.FindElement(_showCart).Text;
                return posibles.Any(p => t.Contains(p));
            });

        public bool IsReponerDisabled()
            => WaitUntilTrue(() => !_driver.FindElement(_reponer).Enabled);

        public void PressReponer() => ClickWhenReady(_reponer);

        public bool CheckDialogError(string expected) => DialogContains(expected);
    }
}
