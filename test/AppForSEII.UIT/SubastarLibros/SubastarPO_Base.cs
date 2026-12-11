namespace AppForSEII.UIT.SubastarLibros
{
    // Blazor vuelve a pintar los elementos mientras Selenium los usa (StaleElementReferenceException).
    // Estos métodos reintentan durante unos segundos en vez de fallar a la primera
    // (misma técnica que ReposicionPO_Base).
    public abstract class SubastaPO_Base : PageObject
    {
        private const int TimeoutSeconds = 20;

        protected SubastaPO_Base(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // selector por atributo: funciona aunque el título tenga espacios o tildes
        protected static By ById(string id) =>
            By.CssSelector($"[id='{id.Replace("'", "\\'")}']");

        protected T Retry<T>(Func<T?> action) where T : class
        {
            var end = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
            Exception? last = null;
            while (DateTime.UtcNow < end)
            {
                try
                {
                    var result = action();
                    if (result != null) return result;
                }
                catch (Exception e) when (e is StaleElementReferenceException
                    || e is NoSuchElementException
                    || e is ElementNotInteractableException
                    || e is ElementClickInterceptedException
                    || e is InvalidElementStateException)
                { last = e; }
                Thread.Sleep(200);
            }
            if (last != null) throw last;
            throw new WebDriverTimeoutException("Timeout esperando un elemento de la página");
        }

        public void ClickWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                if (!el.Displayed || !el.Enabled) return null;
                // centramos el elemento en la pantalla: si Selenium lo deja pegado al borde superior,
                // la barra fija de arriba de la web lo tapa y el clic no llega al botón
                ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", el);
                el.Click();
                return "ok";
            });

        // borra el contenido y escribe el texto; el Tab final lanza el evento change de Blazor
        // (así también se envía el campo vacío cuando text = "")
        protected void TypeWhenReady(By by, string text)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                if (!el.Displayed) return null;
                el.SendKeys(Keys.Control + "a");
                el.SendKeys(Keys.Delete);
                el.SendKeys(text);
                el.SendKeys(Keys.Tab);
                return "ok";
            });

        protected void SelectWhenReady(By select, string optionText)
            => Retry(() =>
            {
                new SelectElement(_driver.FindElement(select)).SelectByText(optionText);
                return "ok";
            });

        protected string TextWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                return el.Displayed ? el.Text.Trim() : null;
            });

        protected bool ExistsNow(By by) => _driver.FindElements(by).Count > 0;

        // espera (hasta 20 s) a que la condición sea cierta; devuelve false si no llega a cumplirse
        public bool WaitUntilTrue(Func<bool> condition)
        {
            var end = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
            while (DateTime.UtcNow < end)
            {
                try { if (condition()) return true; }
                catch (Exception e) when (e is StaleElementReferenceException || e is NoSuchElementException) { }
                Thread.Sleep(300);
            }
            return false;
        }

        // CheckBodyTable (de PageObject) reintentando mientras Blazor termina de pintar la tabla
        protected bool CheckTable(List<string[]> expectedRows, By table)
            => WaitUntilTrue(() => CheckBodyTable(expectedRows, table));

        public bool PageContainsText(string text)
            => WaitUntilTrue(() => _driver.PageSource.Contains(text));

        // Mensaje del diálogo modal (Dialog.razor). Se espera a que el título del diálogo sea "caption"
        // ("Error!" para los errores, "Subasta de libros" para la confirmación), así no se lee por error
        // el texto de un diálogo anterior que todavía se está cerrando.
        // Devuelve el texto para compararlo con Assert.Equal (como GetMessageError en AppForMovies):
        // si el test falla, xUnit muestra el mensaje esperado y el que realmente salió.
        public string GetDialogText(string caption = "Error!")
            => Retry(() =>
            {
                var titulo = _driver.FindElement(By.ClassName("modal-title"));
                if (!titulo.Displayed || titulo.Text.Trim() != caption) return null;
                return _driver.FindElement(By.ClassName("modal-body")).Text.Trim();
            });

        public void PressDialogOk() => ClickWhenReady(By.Id("Button_DialogOK"));

        public void PressDialogCancel() => ClickWhenReady(By.Id("Button_DialogCancel"));
    }
}