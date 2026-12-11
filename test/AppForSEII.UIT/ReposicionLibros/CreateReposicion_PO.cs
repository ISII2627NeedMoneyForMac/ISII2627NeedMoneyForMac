using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // PageObject de la pantalla de datos de la reposicion (/reposiciones/createreposicion):
    // formulario del cliente (nombre, apellidos, telefono, metodo de pago y comentario),
    // tabla con los libros elegidos y dialogos de confirmacion / error.
    public class CreateReposicion_PO : ReposicionPO_Base
    {
        public CreateReposicion_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Rellena el formulario. metodoPago: Visa, GooglePay o PayPal; comentario: "" = no se informa (es opcional)
        public void FillInReposicionInfo(string nombre, string apellido1, string apellido2,
            string telefono, string metodoPago, string comentario)
        {
            TypeWhenReady(By.Id("Nombre"), nombre);
            TypeWhenReady(By.Id("Apellido1"), apellido1);
            TypeWhenReady(By.Id("Apellido2"), apellido2);
            TypeWhenReady(By.Id("Telefono"), telefono);
            SelectWhenReady(By.Id("MetodoPago"), metodoPago);
            if (comentario != "") TypeWhenReady(By.Id("Comentario"), comentario);
        }

        // Boton "Reponer libros" del formulario (abre el dialogo de confirmacion)
        public void PressReponerLibros() => ClickWhenReady(By.Id("Submit"));

        // Boton "Modificar libros": vuelve a la lista conservando el carrito
        public void PressModifyLibros() => ClickWhenReady(By.Id("ModifyLibros"));

        // Quita un libro de la tabla de esta pantalla
        public void RemoveLibro(string titulo) => ClickWhenReady(By.Id("removeLibro_" + titulo));

        // Comprueba las filas de la tabla de libros elegidos (titulo, autor...)
        public bool CheckListOfReposicionItems(List<string[]> expected)
            => CheckTable(expected, By.Id("TableOfReposicionItems"));

        // Mensaje que sale cuando no queda ningun libro seleccionado
        public bool NoLibrosMessageShown()
            => WaitUntilTrue(() => ExistsNow(By.Id("noLibros")));

        // Comprueba el precio total de la pantalla (suma de precio x cantidad). Se compara como numero
        // para no depender de la cultura y se espera a que se actualice al quitar libros.
        public bool TotalIs(decimal expected)
            => WaitUntilTrue(() => ParseDecimal(_driver.FindElement(By.Id("totalPrice")).Text) == expected);

        // Lee la tabla de libros elegidos (titulo, autor, precio de reposicion y cantidad) como una lista de objetos
        public List<ReposicionItemFila> GetItems()
            => Retry(() =>
            {
                var filas = _driver.FindElements(By.CssSelector("#TableOfReposicionItems tbody tr"));
                if (filas.Count == 0) return (List<ReposicionItemFila>?)null;
                return filas.Select(f =>
                {
                    var celdas = f.FindElements(By.TagName("td"));
                    int cantidad = int.Parse(celdas[3].FindElement(By.TagName("input")).GetAttribute("value") ?? "0");
                    return new ReposicionItemFila(celdas[0].Text, celdas[1].Text, ParseDecimal(celdas[2].Text), cantidad);
                }).ToList();
            })!;

        // Lee los datos que hay escritos ahora mismo en el formulario, como un unico objeto
        public DatosReposicion GetDatos()
            => Retry(() =>
            {
                string Valor(string id) => _driver.FindElement(By.Id(id)).GetAttribute("value") ?? "";
                string metodo = new SelectElement(_driver.FindElement(By.Id("MetodoPago"))).SelectedOption.Text;
                return new DatosReposicion(Valor("Nombre"), Valor("Apellido1"), Valor("Apellido2"),
                    Valor("Telefono"), metodo, Valor("Comentario"));
            })!;

        // Mensajes de validacion del formulario (ValidationSummary)
        public bool CheckValidationError(string expectedError) => PageContainsText(expectedError);

        // Dialogo de confirmacion (SaveNot) y de error (Okay): comprueba su texto
        public bool CheckDialogText(string expected) => DialogContains(expected);

        // Acepta el dialogo de confirmacion
        public void ConfirmDialog() => PressDialogOk();

        // Cancela el dialogo de confirmacion
        public void CancelDialog() => PressDialogCancel();
    }
}
