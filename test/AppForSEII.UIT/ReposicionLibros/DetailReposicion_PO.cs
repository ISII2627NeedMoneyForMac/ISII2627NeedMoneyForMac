using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    public class DetailReposicion_PO : ReposicionPO_Base
    {
        public DetailReposicion_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // El recibo se carga de forma asincrona: esperamos a que aparezca el valor esperado
        private bool FieldEquals(string id, string expected)
            => WaitUntilTrue(() => _driver.FindElement(By.Id(id)).Text == expected);

        public bool CheckReposicionInfo(string nombre, string apellidos, string telefono, string metodoPago)
            => FieldEquals("Nombre", nombre)
            && FieldEquals("Apellidos", apellidos)
            && FieldEquals("Telefono", telefono)
            && FieldEquals("MetodoPago", metodoPago);

        public bool CheckComentario(string comentario) => FieldEquals("Comentario", comentario);

        public bool CheckLibrosRepuestos(List<string[]> expected)
            => CheckTable(expected, By.Id("LibrosRepuestos"));
    }
}
