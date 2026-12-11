using System.Globalization;

namespace AppForSEII.UIT.SubastarLibros
{
    // Una fila de la tabla "Libros subastados" del resumen: título, autor, precio de la puja
    // (como lo muestra la página, p. ej. "25,00 €") y descripción ("" si no hay).
    // Es un record: dos filas con los mismos valores son iguales para Assert.Equal.
    public record LibroSubastado(string Titulo, string Autor, string PrecioPuja, string Descripcion);

    // Objeto completo que representa la pantalla de resumen de la subasta (paso 7 del CU):
    // datos del cliente, método de pago, fecha, precio total y libros subastados.
    // Los tests comparan el objeto entero con Assert.Equal (igual que ReposicionRecibo y DatosCompra).
    public record ResumenSubasta(string Nombre, string Apellidos, string Telefono, string MetodoPago,
        DateOnly Fecha, string PrecioSubasta, IReadOnlyList<LibroSubastado> Libros)
    {
        // Un record no compara el contenido de las listas por defecto: lo hacemos aquí
        // (todos los campos iguales y la lista de libros igual elemento a elemento).
        public virtual bool Equals(ResumenSubasta? other)
            => other is not null
            && Nombre == other.Nombre
            && Apellidos == other.Apellidos
            && Telefono == other.Telefono
            && MetodoPago == other.MetodoPago
            && Fecha == other.Fecha
            && PrecioSubasta == other.PrecioSubasta
            && Libros.SequenceEqual(other.Libros);

        // Debe ser coherente con Equals: objetos iguales tienen el mismo hash
        public override int GetHashCode()
            => HashCode.Combine(Nombre, Apellidos, Telefono, MetodoPago, Fecha, PrecioSubasta, Libros.Count);

        // Texto que muestra xUnit cuando el Assert.Equal falla (esperado vs. obtenido)
        public override string ToString()
            => $"Resumen {{ {Nombre} | {Apellidos} | {Telefono} | {MetodoPago} | {Fecha} | {PrecioSubasta} | " +
               $"Libros: [{string.Join(", ", Libros)}] }}";
    }

    // Página /subastas/detailsubasta (paso 7 del CU: resumen de la subasta)
    public class DetailSubasta_PO : SubastaPO_Base
    {
        private readonly By _totalPriceBy = By.Id("TotalPrice");
        private readonly By _filasLibrosBy = By.CssSelector("#LibrosSubastados tbody tr");

        public DetailSubasta_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Lee el resumen que muestra la web y lo devuelve como un objeto.
        // El resumen se carga de forma asíncrona: se espera a que aparezca el precio total.
        // Los libros se ordenan por título porque la API no garantiza el orden
        // (en el objeto esperado también hay que ponerlos ordenados por título).
        public ResumenSubasta GetResumen()
        {
            WaitForBeingVisible(_totalPriceBy);
            return Retry(() =>
            {
                var libros = _driver.FindElements(_filasLibrosBy)
                    .Select(fila => fila.FindElements(By.TagName("td")).Select(td => td.Text.Trim()).ToList())
                    .Select(c => new LibroSubastado(c[0], c[1], c[2], c[3]))
                    .OrderBy(l => l.Titulo)
                    .ToList();

                // la página pinta la fecha con ToString("dd/MM/yyyy HH:mm:ss")
                var fecha = DateTime.ParseExact(_driver.FindElement(By.Id("FechaSubasta")).Text.Trim(),
                    "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

                return new ResumenSubasta(
                    _driver.FindElement(By.Id("Nombre")).Text.Trim(),
                    _driver.FindElement(By.Id("Apellidos")).Text.Trim(),
                    _driver.FindElement(By.Id("Telefono")).Text.Trim(),
                    _driver.FindElement(By.Id("MetodoPago")).Text.Trim(),
                    DateOnly.FromDateTime(fecha),
                    _driver.FindElement(_totalPriceBy).Text.Trim(),
                    libros);
            });
        }
    }
}