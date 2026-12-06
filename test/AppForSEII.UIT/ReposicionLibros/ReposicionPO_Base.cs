using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.ReposicionLibros
{
    // Blazor vuelve a pintar los elementos mientras Selenium los usa, lo que provoca
    // StaleElementReferenceException. Estos metodos reintentan hasta 20 s en vez de fallar.
    public abstract class ReposicionPO_Base : PageObject
    {
        private const int TimeoutSeconds = 20;

        protected ReposicionPO_Base(IWebDriver driver, ITestOutputHelper output)
            : base(driver, output) { }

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

        public void ClickWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                if (!el.Displayed || !el.Enabled) return null;
                el.Click();
                return el.ToString() ?? "ok";
            });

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

        public void SelectWhenReady(By select, string optionText)
            => Retry(() =>
            {
                var s = new SelectElement(_driver.FindElement(select));
                s.SelectByText(optionText);
                return "ok";
            });

        public string TextWhenReady(By by)
            => Retry(() =>
            {
                var el = _driver.FindElement(by);
                return el.Displayed ? el.Text : null;
            })!;

        public bool ExistsNow(By by) => _driver.FindElements(by).Count > 0;

        // espera (hasta 20 s) a que la condicion sea cierta; devuelve false si no llega a cumplirse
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

        public bool CheckTable(List<string[]> expected, By table)
            => WaitUntilTrue(() => CheckBodyTable(expected, table));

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

        public bool PageContainsText(string text)
            => WaitUntilTrue(() => _driver.PageSource.Contains(text));

        public bool DialogContains(string text)
            => WaitUntilTrue(() => _driver.FindElement(By.ClassName("modal-body")).Text.Contains(text));

        public void PressDialogOk() => ClickWhenReady(By.Id("Button_DialogOK"));
        public void PressDialogCancel() => ClickWhenReady(By.Id("Button_DialogCancel"));
    }
}
