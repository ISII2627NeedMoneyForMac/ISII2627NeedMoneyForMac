using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // Clase base de los PageObjects de Reposicion.
    // Blazor vuelve a pintar los elementos de la pagina mientras Selenium los usa, lo que provoca
    // StaleElementReferenceException (el elemento "caduca"). Estos metodos reintentan hasta 20 s
    // en vez de fallar a la primera. Hereda de PageObject (clase comun del proyecto).
    public abstract class ReposicionPO_Base : PageObject
    {
        // Tiempo maximo de espera de cada operacion
        private const int TimeoutSeconds = 20;

        protected ReposicionPO_Base(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

        // Ejecuta "action" una y otra vez hasta que devuelve algo distinto de null.
        // Si lanza una excepcion de Selenium "normal" mientras la pagina se esta pintando, la ignora y reintenta.
        // Si se acaba el tiempo, lanza la ultima excepcion (o un timeout).
        protected T? Retry<T>(Func<T?> action) where T : class
        {
            var end = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
            Exception? last = null;
            while (DateTime.UtcNow < end)
            {
                try
                {
                    var r = action();
                    if (r != null) return r;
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
            throw new WebDriverTimeoutException("Timeout esperando un elemento de la pagina");
        }

        // Hace clic en un elemento en cuanto es visible y esta habilitado
        public void ClickWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                if (!el.Displayed || !el.Enabled) return null;
                el.Click();
                return el.ToString() ?? "ok";
            });

        // Borra el campo y escribe el texto; con tab = true pulsa Tab para disparar el @bind de Blazor
        public void TypeWhenReady(By by, string text, bool tab = false)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                if (!el.Displayed) return null;
                el.Clear();
                el.SendKeys(text);
                if (tab) el.SendKeys(Keys.Tab);
                return "ok";
            });

        // Elige una opcion de un <select> por su texto (espera a que las opciones se hayan cargado)
        public void SelectWhenReady(By select, string optionText)
            => Retry(() =>
            {
                var s = new SelectElement(_driver.FindElement(select));
                s.SelectByText(optionText);
                return "ok";
            });

        // Devuelve el texto de un elemento visible
        public string TextWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                return el.Displayed ? el.Text : null;
            })!;

        // Convierte un texto con un importe ("63,54 €", "Carrito de reposición: 0,00 €", "18.35") en decimal,
        // sin depender de la cultura (coma o punto decimal): se queda solo con digitos, comas y puntos
        protected static decimal ParseDecimal(string texto)
        {
            var limpio = new string(texto.Where(c => char.IsDigit(c) || c == ',' || c == '.').ToArray())
                .Replace(',', '.');
            return decimal.Parse(limpio, System.Globalization.CultureInfo.InvariantCulture);
        }

        // true si el elemento existe ahora mismo (sin esperar)
        public bool ExistsNow(By by) => _driver.FindElements(by).Count > 0;

        // Espera (hasta 20 s) a que la condicion sea cierta; devuelve false si nunca llega a cumplirse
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

        // Compara el principio de cada fila de una tabla con lo esperado (usa CheckBodyTable del PageObject comun)
        public bool CheckTable(List<string[]> expected, By table)
            => WaitUntilTrue(() => CheckBodyTable(expected, table));

        // Espera a que la tabla tenga al menos "min" filas y devuelve cuantas tiene
        public int CountRowsAtLeast(By table, int min)
        {
            int n = 0;
            WaitUntilTrue(() =>
            {
                n = _driver.FindElement(table).FindElement(By.TagName("tbody"))
                    .FindElements(By.TagName("tr")).Count;
                return n >= min;
            });
            return n;
        }

        // true si el codigo de la pagina contiene el texto (por ejemplo, un mensaje de validacion)
        public bool PageContainsText(string text)
            => WaitUntilTrue(() => _driver.PageSource.Contains(text));

        // true si el cuerpo del dialogo modal (Dialog.razor) contiene el texto
        public bool DialogContains(string text)
            => WaitUntilTrue(() => _driver.FindElement(By.ClassName("modal-body")).Text.Contains(text));

        // Botones del dialogo: aceptar y cancelar
        public void PressDialogOk() => ClickWhenReady(By.Id("Button_DialogOK"));
        public void PressDialogCancel() => ClickWhenReady(By.Id("Button_DialogCancel"));
    }
}
