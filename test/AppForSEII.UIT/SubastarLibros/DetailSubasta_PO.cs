namespace AppForSEII.UIT.SubastarLibros
{
    // Página /subastas/detailsubasta (paso 7 del CU: resumen de la subasta)
    public class DetailSubasta_PO : SubastaPO_Base
    {
        private readonly By _totalPriceBy = By.Id("TotalPrice");
        private readonly By _filasLibrosBy = By.CssSelector("#LibrosSubastados tbody tr");

        public DetailSubasta_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // datos del cliente y método de pago (el resumen se carga de forma asíncrona)
        public bool CheckSubastaInfo(string nombre, string apellidos, string telefono, string metodoPago)
            => FieldEquals(By.Id("Nombre"), nombre)
            && FieldEquals(By.Id("Apellidos"), apellidos)
            && FieldEquals(By.Id("Telefono"), telefono)
            && FieldEquals(By.Id("MetodoPago"), metodoPago);

        // precio total de la subasta (suma de las pujas), p. ej. "55,00 €"
        public bool CheckPrecioSubasta(string expectedPrecio) => FieldEquals(_totalPriceBy, expectedPrecio);

        // la fecha la pone la API al crear la subasta: debe ser la de ahora (margen de 1 minuto)
        public bool CheckFechaSubasta(DateTime expectedFecha)
        {
            var actualFecha = DateTime.Parse(TextWhenReady(By.Id("FechaSubasta")));
            return (actualFecha - expectedFecha).Duration() < TimeSpan.FromMinutes(1);
        }

        // cada fila esperada: título, autor, precio de la puja y descripción (si la hay).
        // El orden en que la API devuelve los libros no está garantizado, así que cada fila
        // esperada debe coincidir con alguna fila de la tabla (y el número de filas debe ser el mismo)
        public bool CheckLibrosSubastados(List<string[]> expectedLibros)
        {
            var expectedRows = expectedLibros.Select(e => string.Join(" ", e)).ToList();
            List<string> actualRows = new List<string>();

            bool result = WaitUntilTrue(() =>
            {
                actualRows = _driver.FindElements(_filasLibrosBy).Select(f => f.Text).ToList();
                return actualRows.Count == expectedRows.Count
                    && expectedRows.All(e => actualRows.Any(a => a.StartsWith(e)));
            });

            if (!result)
                _output.WriteLine($"Error: \n expected rows: {string.Join(" / ", expectedRows)} \n actual rows: {string.Join(" / ", actualRows)}");
            return result;
        }
    }
}