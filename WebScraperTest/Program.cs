using HtmlAgilityPack;
using System;
using System.Net.Http;
using Microsoft.Playwright;
using System.Threading.Tasks;
using WebScraperTest.Entities;
using System.Net.NetworkInformation;

namespace WebScraper {
    class Program {
        static async Task Main(String[] args) {

            Console.Clear();
            List<WeatherConditions> weatherConditionsList = new List<WeatherConditions>();

            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions {
                Headless = true
            });
            var page = await browser.NewPageAsync();
            Console.WriteLine("loading page");
            await page.GotoAsync("https://weather.com/en-ZA/weather/today/l/-33.92,18.42", new PageGotoOptions {
                Timeout = 1000000
            });
            Console.WriteLine("finished loading");

            Console.Clear();
            Console.WriteLine("Program is ready \nPlease follow upcoming prompts to find the weather for each city you would like to see \nOnce completed you will be prompted to either exit or continue to another city \nPress enter to continue and enjoy <3<3");
            string input = "";
            do {
                input = Console.ReadLine();
                weatherConditionsList.Add(await ScrapeDynamically(page));
                Console.WriteLine("Type 'exit' to quit and see the cities temperatures\nOr press enter to continue to select another city to add to the list");
                input = Console.ReadLine();
            } while (input != "exit");

            writeTheWeather(weatherConditionsList);
        }

        public static async Task<WeatherConditions> ScrapeDynamically(Microsoft.Playwright.IPage page) {
            Console.Clear();
            Console.WriteLine("Enter city to lookup:");
            var city = Console.ReadLine();

            var searchBar = page.GetByRole(AriaRole.Banner, new() { Name = "Menu" }).GetByTestId("searchModalInputBox");
            await searchBar.ClickAsync();

            Console.WriteLine("looking up " + city);
            await searchBar.TypeAsync(city, new LocatorTypeOptions {
                Delay = 1000
            });

            await page.GetByRole(AriaRole.Listbox).WaitForAsync();
            var searchResults = await page.Locator(".Button--default--osTe5.ListItem--listItem--UuEqg.SearchedLocations--ListboxOption--ZSbqb")
                .AllAsync();

            Console.WriteLine($"Found {searchResults.Count} results");

            Console.WriteLine("Please select a location");
            for (var i = 0; i < searchResults.Count; i++) {

                var locations = await searchResults[i].Locator(".SearchedLocations--shortName--BBFCA").AllAsync();
                var locationsArea = await searchResults[i].Locator(".SearchedLocations--longName--zlQ6T").AllAsync();

                for (int j = 0; j < locations.Count; j++) {
                    var location = await locations[j].TextContentAsync();
                    var area = await locationsArea[j].TextContentAsync();
                    Console.WriteLine($"[{i.ToString()}] {location}, {area}");
                }
            }

            int number;
            Boolean invalidInt = true;
            do {
                String locationSelection = Console.ReadLine();
                if (!int.TryParse(locationSelection, out number)) {
                    Console.WriteLine("Invalid selection");
                } else {
                    invalidInt = false;
                }
            } while (invalidInt);

            return await RetrieveSelectionUrl(number, searchResults, page);
        }

        public static async Task<WeatherConditions> RetrieveSelectionUrl(int selection, IReadOnlyList<Microsoft.Playwright.ILocator> searchResults, Microsoft.Playwright.IPage page) {
            await searchResults[selection].ClickAsync();
            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
            var currentUrl = page.Url;
            return ScrapeData(currentUrl);
        }

        public static WeatherConditions ScrapeData(String url) {
            WeatherConditions weatherConditions = new WeatherConditions();

            var httpClient = new HttpClient();
            var html = httpClient.GetStringAsync(url).Result;

            //load html into document
            var htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(html);

            //Get temperaterure
            var temperatureElement = htmlDocument.DocumentNode.SelectSingleNode("//span[@class='CurrentConditions--tempValue--zUBSz']");
            var temperature = temperatureElement.InnerText.Trim();
            weatherConditions.CurrentTemperature = temperature;
            //Console.WriteLine("temperature: " + temperature)

            //Get Day Temperature
            var dayTemperatureElement = htmlDocument.DocumentNode.SelectSingleNode("//div[@class='CurrentConditions--tempHiLoValue--Og9IG']");
            String dayNightTemps = dayTemperatureElement.InnerText.Trim();

            String[] dayNightTempsList = dayNightTemps.Split((char[])null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            weatherConditions.DayTemperature = dayNightTempsList[1];
            weatherConditions.NightTemperature = dayNightTempsList[4];

            //Get condition
            var conditionElement = htmlDocument.DocumentNode.SelectSingleNode("//div[@class='CurrentConditions--phraseValue---VS-k']");
            var condition = conditionElement.InnerText.Trim();
            weatherConditions.Condition = condition;

            //Get location
            var locationElement = htmlDocument.DocumentNode.SelectSingleNode("//h1[@class='CurrentConditions--location--yub4l']");
            var location = locationElement.InnerText.Trim();
            weatherConditions.Location = location;

            return weatherConditions;
        }
        public static void writeTheWeather(List<WeatherConditions> weatherConditions) {
            Console.Clear();
            foreach (var weatherCondition in weatherConditions) {
                Console.WriteLine("================================================");
                Console.WriteLine($"------{weatherCondition.Location}------");
                Console.WriteLine($"Current Temp: {weatherCondition.CurrentTemperature}");
                Console.WriteLine($"Condition: {weatherCondition.Condition}");
                Console.WriteLine($"Day's Peak: {weatherCondition.DayTemperature}");
                Console.WriteLine($"Night's Peak: {weatherCondition.NightTemperature}");
            }
        }
    }
}