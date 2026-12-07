using Microsoft.Web.WebView2.Core;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace KuryeKargoUygulamasi
{
    public partial class MainWindow : Window
    {

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void AddPackage_Click(object sender, RoutedEventArgs e)
        {
            Window popup = new Window
            {
                Title = "Yeni Paket Ekle",
                Width = 400,
                Height = 300,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White
            };

            StackPanel panel = new StackPanel
            {
                Margin = new Thickness(25)
            };

            TextBox pickup = new TextBox
            {
                Height = 35,
                FontSize = 14
            };

            TextBox destination = new TextBox
            {
                Height = 35,
                FontSize = 14
            };

            panel.Children.Add(new TextBlock
            {
                Text = "Kargonun alınacağı adres",
                Margin = new Thickness(0, 0, 0, 8)
            });

            panel.Children.Add(pickup);

            panel.Children.Add(new TextBlock
            {
                Text = "Teslim edileceği adres",
                Margin = new Thickness(0, 20, 0, 8)
            });

            panel.Children.Add(destination);

            panel.Children.Add(new TextBlock
            {
                Text = "Adresler Matematiksel Konum Olarak Girilmelidir!",
                Margin = new Thickness(0, 5, 0, 0),
                Foreground = Brushes.Red
            });

            Button save = new Button
            {
                Content = "Paketi Kaydet",
                Height = 40,
                Margin = new Thickness(0, 10, 0, 0),
                Background = Brushes.SteelBlue,
                Foreground = Brushes.White,
            };

            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(16));
            border.SetValue(Border.BackgroundProperty, Brushes.SteelBlue);

            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(content);

            var template = new ControlTemplate(typeof(Button))
            {
                VisualTree = border
            };

            save.Template = template;


            save.Click += async (s, args) =>
            {
                if (string.IsNullOrWhiteSpace(pickup.Text) || string.IsNullOrWhiteSpace(destination.Text))
                {
                    MessageBox.Show("İki konumu da girmelisin.");
                    return;
                }

                try
                {
                    string[] pickupCoords = pickup.Text.Split(' ');
                    string[] destinationCoords = destination.Text.Split(' ');

                    if (pickupCoords.Length != 2 ||
                        destinationCoords.Length != 2 ||
                        !double.TryParse(pickupCoords[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double pLat) ||
                        !double.TryParse(pickupCoords[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double pLon) ||
                        !double.TryParse(destinationCoords[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double dLat) ||
                        !double.TryParse(destinationCoords[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double dLon))
                    {
                        MessageBox.Show("Koordinatları doğru formatta gir: Enlem Boylam");
                        return;
                    }

                    if (pLat < -90 || pLat > 90 || pLon < -180 || pLon > 180 ||
                        dLat < -90 || dLat > 90 || dLon < -180 || dLon > 180)
                    {
                        MessageBox.Show("Geçersiz koordinat aralığı.");
                        return;
                    }

                    save.IsEnabled = false;

                    string pickupAddress = await GetAddressAsync(pLat, pLon);

                    await Task.Delay(1100);

                    string destinationAddress = await GetAddressAsync(dLat, dLon);


                    Package newPackage = new Package
                    {
                        Id = nextPackageId++,
                        PickupAddress = pickupAddress,
                        DestinationAddress = destinationAddress,
                        PickupLatitude = pLat,
                        PickupLongitude = pLon,
                        DestinationLatitude = dLat,
                        DestinationLongitude = dLon
                    };

                    packages.Add(newPackage);

                    StackPanel itemPanel = new StackPanel();

                    TextBlock title = new TextBlock
                    {
                        Text = $"Paket {newPackage.Id}",
                        FontWeight = FontWeights.Bold,
                        FontSize = 16,
                        Foreground = Brushes.White
                    };

                    TextBlock addresses = new TextBlock
                    {
                        Text = $"Alış: {newPackage.PickupAddress}\nTeslim: {newPackage.DestinationAddress}",
                        FontSize = 13,
                        Foreground = Brushes.LightGray,
                        Margin = new Thickness(0, 5, 0, 0)
                    };

                    itemPanel.Children.Add(title);
                    itemPanel.Children.Add(addresses);

                    PackageList.Items.Add(itemPanel);

                    popup.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Adres bulunamadı: " + ex.Message);
                }
                finally
                {
                    save.IsEnabled = true;
                }

                await UpdateMapMarkers();

            };


            panel.Children.Add(save);

            popup.Content = panel;
            popup.ShowDialog();
        }


        private static readonly HttpClient httpClient = new HttpClient();

        private async Task<string> GetAddressAsync(double lat, double lon)
        {
            string url = $"https://nominatim.openstreetmap.org/reverse?lat={lat.ToString(CultureInfo.InvariantCulture)}&lon={lon.ToString(CultureInfo.InvariantCulture)}&format=jsonv2&addressdetails=1&accept-language=tr";

            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CourierPlanner/1.0");

            var response = await httpClient.GetStringAsync(url);

            using JsonDocument doc = JsonDocument.Parse(response);

            var address = doc.RootElement.GetProperty("address");

            string? mahalle =
                address.TryGetProperty("neighbourhood", out var n) ? n.GetString() :
                address.TryGetProperty("suburb", out var s) ? s.GetString() :
                address.TryGetProperty("quarter", out var q) ? q.GetString() :
                "Mahalle bulunamadı";

            string? ilce =
                address.TryGetProperty("city_district", out var d) ? d.GetString() :
                address.TryGetProperty("town", out var t) ? t.GetString() :
                address.TryGetProperty("county", out var c) ? c.GetString() :
                "İlçe bulunamadı";

            return $"{mahalle} / {ilce}";
        }

        private int nextPackageId = 1;
        private List<Package> packages = new List<Package>();

        async void PackageList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (PackageList.SelectedIndex == -1)
                return;

            if (PackageList.SelectedItem is not StackPanel selectedPanel)
                return;

            TextBlock? title = selectedPanel.Children[0] as TextBlock;

            if (title == null)
                return;

            int packageId = int.Parse(title.Text.Replace("Paket ", ""));

            MessageBoxResult result = MessageBox.Show($"{title.Text} silmek istediğinize emin misiniz?", "Paketi Sil", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Package? package = packages.FirstOrDefault(p => p.Id == packageId);

                if (package == null)
                {
                    MessageBox.Show("Paket bulunamadı.");
                    return;
                }
                packages.Remove(package);
                PackageList.Items.Remove(selectedPanel);

                if (MapView.CoreWebView2 != null)
                {
                    await MapView.ExecuteScriptAsync($"removePackageMarkers({package.Id});");
                }
            }
        }


        private CsrGraph? roadGraph;
        private RoutePlanner? routePlanner;
        private double courierLat = 41.0370;
        private double courierLon = 28.9850;

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await MapView.EnsureCoreWebView2Async();

            MapView.CoreWebView2.WebMessageReceived += (s, args) =>
            {
                using var doc = JsonDocument.Parse(args.WebMessageAsJson);
                courierLat = doc.RootElement.GetProperty("lat").GetDouble();
                courierLon = doc.RootElement.GetProperty("lon").GetDouble();
            };

            MapView.CoreWebView2.PermissionRequested += (sender, args) =>
            {
                if (args.PermissionKind == CoreWebView2PermissionKind.Geolocation)
                {
                    MessageBoxResult result = MessageBox.Show("Uygulamanın mevcut konumunuza erişmesine izin veriyor musunuz?", "Konum İzni", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    args.State = result == MessageBoxResult.Yes ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;

                    args.SavesInProfile = true;
                }
            };

            string mapFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory);
            MapView.CoreWebView2.SetVirtualHostNameToFolderMapping("courier.local", mapFolder, CoreWebView2HostResourceAccessKind.Allow);
            MapView.Source = new Uri("https://courier.local/map.html");

            string osmPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Extracted", "istanbul_arac_yollari.osm.pbf");
            string cachePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "istanbul.graph");

            roadGraph = await Task.Run(() => new OsmGraphLoader().LoadGraph(osmPath));

            GC.Collect();

            routePlanner = new RoutePlanner(roadGraph);

            MessageBox.Show($"Graf yüklendi!\nDüğüm sayısı: {roadGraph.NodeCount}\nBağlantı sayısı: {roadGraph.EdgeCount}");
        }

        private async Task UpdateMapMarkers()
        {
            if (MapView.CoreWebView2 == null)
                return;

            foreach (Package package in packages)
            {
                string pickupName = System.Text.Json.JsonSerializer.Serialize(package.PickupAddress);
                string destinationName = System.Text.Json.JsonSerializer.Serialize(package.DestinationAddress);

                string script = $@"addPackageMarkers(
                {package.Id},
                {package.PickupLatitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},
                {package.PickupLongitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},
                {package.DestinationLatitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},
                {package.DestinationLongitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},
                {pickupName},
                {destinationName});";

                await MapView.ExecuteScriptAsync(script);
            }
        }

        private async void CalculateRoute_Click(object sender, RoutedEventArgs e)
        {
            if (routePlanner == null)
            {
                MessageBox.Show("Graf henüz yüklenmedi.");
                return;
            }

            if (packages.Count == 0)
            {
                MessageBox.Show("Önce paket eklemelisin.");
                return;
            }

            var button = (Button)sender;
            button.IsEnabled = false;

            try
            {
                var snapshot = packages.ToList();
                var planner = routePlanner;

                var result = await Task.Run(() => planner.Plan(courierLat, courierLon, snapshot));

                if (result == null)
                {
                    MessageBox.Show("Rota bulunamadı. Noktalardan biri yol ağına bağlı olmayabilir.");
                    return;
                }

                string coords = JsonSerializer.Serialize(result.Points.Select(p => new[] { p.Lat, p.Lon }));
                string js = $"(function(){{ try {{ drawRoute({coords}); return 'ok, nokta sayisi: ' + routeLine.getLatLngs().length; }} catch (e) {{ return 'hata: ' + e.message; }} }})()";
                string jsResult = await MapView.ExecuteScriptAsync(js);
                MessageBox.Show("Harita cevabı: " + jsResult);

                MessageBox.Show(
                    $"Toplam mesafe: {result.TotalMeters / 1000:F1} km\n\n" +
                    string.Join("\n", result.Steps.Select((s, i) => $"{i + 1}. {s}")));
            }
            finally
            {
                button.IsEnabled = true;
            }
        }
    }
}