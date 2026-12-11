namespace Selenium_Test
{
    using OpenQA.Selenium;
    using OpenQA.Selenium.Chrome;
    using OpenQA.Selenium.Support.UI;

    namespace Test_Smart_Station
    {
        public class AddJourneyUiTest : IDisposable
        {
            private const string BaseUrl = "http://localhost:5173";

            //private const string BaseUrl2 = "https://smart-station-rest-d0db4913-f4c3exh7gxd6fvhh.westeurope-01.azurewebsites.net/";

            private readonly IWebDriver _driver;
            private readonly WebDriverWait _wait;

            public AddJourneyUiTest()
            {
                var options = new ChromeOptions();
                options.AddArgument("--ignore-certificate-errors");
                _driver = new ChromeDriver();
                _driver.Manage().Window.Maximize();
                _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(20));
            }

            // Samler alt, der kan hjælpe, når noget fejler
            private string Diagnose()
            {
                string sidelog;
                try
                {
                    var liste = (IReadOnlyCollection<object>)((IJavaScriptExecutor)_driver)
                        .ExecuteScript("return window.__log || [];");
                    sidelog = string.Join("\n", liste.Select(o => o?.ToString()));
                }
                catch
                {
                    sidelog = "(kunne ikke hentes)";
                }

                var beskeder = string.Join(" | ",
                    _driver.FindElements(By.CssSelector(".field-error, .submission-error, .submission-success"))
                           .Select(e => e.Text));

                var billede = Path.Combine(Path.GetTempPath(), "selenium-fejl.png");
                try { ((ITakesScreenshot)_driver).GetScreenshot().SaveAsFile(billede); }
                catch { billede = "(skærmbillede kunne ikke gemmes)"; }

                return $"Adresse: {_driver.Url}\nBeskeder på siden: {beskeder}\n" +
                       $"Skærmbillede: {billede}\nSidens log:\n{sidelog}";
            }

            // Venter til elementet findes og kan ses. Fejler med forklaring.
            private IWebElement WaitFor(By by)
            {
                try
                {
                    return _wait.Until(d => d.FindElements(by).FirstOrDefault(e => e.Displayed))!;
                }
                catch (WebDriverTimeoutException)
                {
                    throw new Exception($"Kunne ikke finde {by}.\n{Diagnose()}");
                }
            }

            [Fact]
            public void AddJourney_FraKalender_GemmerRejseOgViserDenIKalenderen()
            {
                var js = (IJavaScriptExecutor)_driver;

                // 1. Gå ind på kalenderen
                _driver.Navigate().GoToUrl($"{BaseUrl}/calendar-overview");
                WaitFor(By.CssSelector("td.clickable-day"));

                // 2. Vælg en tilfældig dag i oktober og klik på den
                var dage = _driver.FindElements(By.CssSelector("td.clickable-day"));
                var valgtDag = dage[Random.Shared.Next(dage.Count)];
                var date = valgtDag.GetAttribute("aria-label")!.Replace("Se rejse for ", "");
                valgtDag.Click();

                // 3. Tryk på "Tilføj rejse"
                WaitFor(By.CssSelector(".add-journey-button")).Click();

                // 4. Udfyld formularen
                new SelectElement(WaitFor(By.Id("arrivalTime"))).SelectByValue("08");
                new SelectElement(WaitFor(By.CssSelector("select[aria-label='Vælg minut']"))).SelectByValue("30");
                WaitFor(By.Id("startLocation")).SendKeys("Torvet 1, 4600 Køge");
                WaitFor(By.Id("destination")).SendKeys("Rådhuspladsen 1, 1550 København");
                WaitFor(By.Id("prepMinutes")).SendKeys("30");
                WaitFor(By.Id("journeyMinutes")).SendKeys("45");

                // 5. Gem: send formularen fra kode og vent på enten succes eller fejl
                js.ExecuteScript("document.querySelector('form').requestSubmit();");

                var result = WaitFor(By.CssSelector(".submission-success, .submission-error"));
                Assert.True(
                    result.GetAttribute("class")!.Contains("submission-success"),
                    $"Gemning fejlede.\n{Diagnose()}");

                // 6. Gå ud af formularen og ind på kalenderen igen, og tjek at dagen nu har en rejse
                _driver.Navigate().GoToUrl($"{BaseUrl}/calendar-overview");
                var marker = WaitFor(By.CssSelector(
                    $"td[aria-label='Se rejse for {date}'] .journey-status--yes"));
                Assert.True(marker.Displayed);

            }

            public void Dispose() => _driver.Quit();
        }
    }
}