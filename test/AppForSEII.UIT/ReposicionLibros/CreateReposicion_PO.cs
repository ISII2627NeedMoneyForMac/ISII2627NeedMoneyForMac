using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    public class CreateReposicion_PO : ReposicionPO_Base
    {
        public CreateReposicion_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // metodoPago: Visa, GooglePay o PayPal; comentario: "" = no se informa (es opcional)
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

        public void PressReponerLibros() => ClickWhenReady(By.Id("Submit"));

        public void PressModifyLibros() => ClickWhenReady(By.Id("ModifyLibros"));

        public void RemoveLibro(string titulo) => ClickWhenReady(By.Id("removeLibro_" + titulo));

        public bool CheckListOfReposicionItems(List<string[]> expected)
            => CheckTable(expected, By.Id("TableOfReposicionItems"));

        public bool NoLibrosMessageShown()
            => WaitUntilTrue(() => ExistsNow(By.Id("noLibros")));

        public string GetTotalPrice() => TextWhenReady(By.Id("totalPrice"));

        // mensajes del ValidationSummary
        public bool CheckValidationError(string expectedError) => PageContainsText(expectedError);

        // dialogo de confirmacion (SaveNot) y de error (Okay)
        public bool CheckDialogText(string expected) => DialogContains(expected);

        public void ConfirmDialog() => PressDialogOk();

        public void CancelDialog() => PressDialogCancel();
    }
}
