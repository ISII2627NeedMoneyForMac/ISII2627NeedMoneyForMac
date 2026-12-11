using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // PageObject de la pantalla de detalle / recibo de la reposicion (/reposiciones/detailreposicion).
    public class DetailReposicion_PO : ReposicionPO_Base
    {
        public DetailReposicion_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Lee la pantalla de detalle completa y la devuelve como un unico objeto (ReposicionRecibo),
        // para que el test lo compare entero con Assert.Equal.
        // El recibo se carga de forma asincrona, por eso se reintenta hasta que aparece.
public ReposicionRecibo GetRecibo()
{
    // Espera a estar de verdad en la pantalla del recibo (el formulario tambien tiene un campo "Nombre")
    WaitUntilTrue(() => _driver.Url.Contains("detailreposicion", StringComparison.OrdinalIgnoreCase));
    return Retry(() =>
    {
                // datos del cliente y de la reposicion
                string nombre = _driver.FindElement(By.Id("Nombre")).Text;
                string apellidos = _driver.FindElement(By.Id("Apellidos")).Text;
                string telefono = _driver.FindElement(By.Id("Telefono")).Text;
                string metodoPago = _driver.FindElement(By.Id("MetodoPago")).Text;
                // fecha de la reposicion ("dd/MM/yyyy HH:mm:ss") y precio total (se compara como numero)
                string fechaTexto = _driver.FindElement(By.Id("FechaReposicion")).Text;
                var fecha = DateOnly.FromDateTime(DateTime.ParseExact(fechaTexto, "dd/MM/yyyy HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture));
                decimal precioTotal = ParseDecimal(_driver.FindElement(By.Id("TotalPrice")).Text);
                // el comentario es opcional: si no se escribio, la fila no existe
                string comentario = _driver.FindElements(By.Id("Comentario")).FirstOrDefault()?.Text ?? "";

                // filas de la tabla de libros repuestos (una por libro; cada fila tiene el id ReposicionItem_<titulo>)
                var filas = _driver.FindElements(By.CssSelector("#LibrosRepuestos tr[id^='ReposicionItem_']"));
                if (filas.Count == 0) return (ReposicionRecibo?)null;

                // cada fila tiene tres celdas: titulo, autor y cantidad
                var libros = filas.Select(f =>
                {
                    var celdas = f.FindElements(By.TagName("td"));
                    return new ReciboLibro(celdas[0].Text, celdas[1].Text, int.Parse(celdas[2].Text));
                }).ToList();

                return new ReposicionRecibo(nombre, apellidos, telefono, metodoPago, comentario, fecha, precioTotal, libros);
               })!;
}
    }
}
