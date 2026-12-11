namespace AppForSEII.UIT.SubastarLibros
{
    // Página /subastas/createsubasta (pasos 5 y 6 del CU)
    public class CreateSubasta_PO : SubastaPO_Base
    {
        private readonly By _nombreBy = By.Id("Nombre");
        private readonly By _apellidosBy = By.Id("Apellidos");
        private readonly By _telefonoBy = By.Id("Telefono");
        private readonly By _metodoPagoBy = By.Id("MetodoPago");
        private readonly By _descripcionBy = By.Id("Descripcion");
        private readonly By _submitBy = By.Id("Submit");
        private readonly By _modifyLibrosBy = By.Id("ModifyLibros");
        private readonly By _totalPriceBy = By.Id("totalPrice");
        private readonly By _noLibrosBy = By.Id("noLibros");
        private readonly By _tableOfSubastaItemsBy = By.Id("TableOfSubastaItems");
        // el <ValidationSummary /> de Blazor se pinta como <ul class="validation-errors">
        private readonly By _validationErrorBy = By.ClassName("validation-errors");

        public CreateSubasta_PO(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        public bool WaitForCreateLoaded() => WaitUntilTrue(() => ExistsNow(_nombreBy));

        // metodoPago: Visa, GooglePay o PayPal; descripcion: "" = no se escribe (es opcional)
        public void FillInSubastaInfo(string nombre, string apellidos, string telefono,
            string metodoPago, string descripcion)
        {
            TypeWhenReady(_nombreBy, nombre);
            TypeWhenReady(_apellidosBy, apellidos);
            TypeWhenReady(_telefonoBy, telefono);
            SelectWhenReady(_metodoPagoBy, metodoPago);
            if (descripcion != "") TypeWhenReady(_descripcionBy, descripcion);
        }

        public void SetPrecioPuja(string titulo, string precioPuja)
            => TypeWhenReady(ById($"precioPuja_{titulo}"), precioPuja);

        public void RemoveLibro(string titulo)
        {
            ClickWhenReady(ById($"removeLibro_{titulo}"));
            WaitUntilTrue(() => !ExistsNow(ById($"removeLibro_{titulo}")));
        }

        // cada fila esperada: título, autor y editorial
        public bool CheckListOfSubastaItems(List<string[]> expectedItems)
            => CheckTable(expectedItems, _tableOfSubastaItemsBy);

        // precio total de la subasta tal y como lo muestra la página (sin el símbolo €), p. ej. "2,00"
        public string GetPrecioTotal() => TextWhenReady(_totalPriceBy);

        public bool NoLibrosMessageShown() => WaitUntilTrue(() => ExistsNow(_noLibrosBy));

        public void PressConfirmarPujas() => ClickWhenReady(_submitBy);

        public void PressModifyLibros() => ClickWhenReady(_modifyLibrosBy);

        // diálogo de confirmación: "Save" confirma la subasta, "Don't Save" vuelve al formulario
        public void ConfirmDialog() => PressDialogOk();

        public void CancelDialog() => PressDialogCancel();

        public bool IsDialogClosed() => WaitUntilTrue(() => !ExistsNow(By.ClassName("modal-body")));

        public string ReturnValidationError() => TextWhenReady(_validationErrorBy);
    }
}