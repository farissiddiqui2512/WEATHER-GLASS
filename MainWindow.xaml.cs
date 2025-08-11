// FILE: MainWindow.xaml.cs  (drop-in fixed)

using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace WeatherGlass
{
    public partial class MainWindow : Window
    {
        // static to avoid handler/socket issues and designer warnings
        private static readonly HttpClient _http = new HttpClient();

        public MainWindow()
        {
            InitializeComponent();                // <-- (line 17 ok)
            CityBox.Text = "Karachi";             // <-- (line 18 ok; ensure XAML has x:Name="CityBox")
            _ = LoadForCity("Karachi");           // <-- (line 24 ok)
        }

        private async void SearchBtn_Click(object sender, RoutedEventArgs e)
        {
            await LoadForCity(CityBox.Text?.Trim());
        }

        private async Task LoadForCity(string city)
        {
            if (string.IsNullOrWhiteSpace(city)) return;

            try
            {
                CityTitle.Text = $"{city} — loading...";   // <-- (line 33 ok; ensure x:Name="CityTitle")

                // 1) Geocode
                var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city)}&count=1";
                var geoJson = await _http.GetStringAsync(geoUrl);
                var geo = JObject.Parse(geoJson);
                var first = geo["results"]?.FirstOrDefault();
                if (first == null)
                {
                    MessageBox.Show("City not found.");
                    return;
                }

                // explicit casts (safer with JObject)
                double lat = (double)first["latitude"];
                double lon = (double)first["longitude"];
                string resolved = $"{(string)first["name"]}, {(string)first["country"]}";

                // 2) Weather
                var wUrl =
                    $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                    $"&current=temperature_2m,relative_humidity_2m,apparent_temperature,pressure_msl,wind_speed_10m" +
                    $"&daily=temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto";

                var wJson = await _http.GetStringAsync(wUrl);
                var w = JObject.Parse(wJson);

                var current = w["current"];
                double cTemp   = (double?)(current?["temperature_2m"])       ?? 0.0;
                double feels   = (double?)(current?["apparent_temperature"])  ?? 0.0;
                double humidity= (double?)(current?["relative_humidity_2m"])  ?? 0.0;
                double wind    = (double?)(current?["wind_speed_10m"])        ?? 0.0;
                double pressure= (double?)(current?["pressure_msl"])          ?? 0.0;

                CityTitle.Text      = resolved;
                CurrentTemp.Text    = $"{cTemp:0.#}°C";                       // <-- (line 63 ok; ensure x:Name="CurrentTemp")
                CurrentSummary.Text = $"Feels like {feels:0.#}°C";            // <-- (line 64 ok; x:Name="CurrentSummary")

                WindText.Text       = $"{wind:0.#}";                          // <-- (line 65 ok; x:Name="WindText")
                HumidityText.Text   = $"{humidity:0}";                        // <-- (line 67 ok; x:Name="HumidityText")
                PressureText.Text   = $"{pressure:0}";                        // <-- (line 68 ok; x:Name="PressureText")

                // Daily arrays (null-safe)
                var daily   = w["daily"];
                var dates   = daily?["time"]?.Select(t => DateTime.Parse((string)t)).ToList() ?? new List<DateTime>();
                var tmax    = daily?["temperature_2m_max"]?.Select(v => (double)v).ToList()   ?? new List<double>();
                var tmin    = daily?["temperature_2m_min"]?.Select(v => (double)v).ToList()   ?? new List<double>();
                var sunrise = daily?["sunrise"]?.Select(s => DateTime.Parse((string)s)).ToList() ?? new List<DateTime>();
                var sunset  = daily?["sunset"]?.Select(s => DateTime.Parse((string)s)).ToList()  ?? new List<DateTime>();

                var items = new List<ForecastItem>();
                for (int i = 0; i < dates.Count; i++)
                {
                    items.Add(new ForecastItem
                    {
                        Date    = dates[i].ToString("ddd, dd MMM"),
                        TempMax = $"↑ {(i < tmax.Count ? tmax[i] : 0):0.#}°C",
                        TempMin = $"↓ {(i < tmin.Count ? tmin[i] : 0):0.#}°C",
                        Sunrise = (i < sunrise.Count ? sunrise[i] : DateTime.MinValue).ToString("HH:mm"),
                        Sunset  = (i < sunset.Count  ? sunset[i]  : DateTime.MinValue).ToString("HH:mm"),
                    });
                }

                ForecastList.ItemsSource = items;                               // <-- (line 69 ok; x:Name="ForecastList")

                if (items.Any())
                {
                    SunriseText.Text = items[0].Sunrise;                        // <-- (line 92 ok; x:Name="SunriseText")
                    SunsetText.Text  = items[0].Sunset;                         // <-- (line 96 ok; x:Name="SunsetText")
                }
                else
                {
                    SunriseText.Text = "--:--";                                 // <-- (line 97 ok)
                    SunsetText.Text  = "--:--";                                 // <-- (line 101 ok)
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);                        // <-- (line 102 ok)
            }
        }

        public class ForecastItem
        {
            public string Date { get; set; }
            public string TempMax { get; set; }
            public string TempMin { get; set; }
            public string Sunrise { get; set; }
            public string Sunset { get; set; }
        }
    }
}
