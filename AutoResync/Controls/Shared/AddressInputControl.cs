using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace AutoResync.Controls.Shared
{
    public partial class AddressInputControl : UserControl
    {
        private static readonly Dictionary<string, string[]> PhProvincesAndCities =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "Metro Manila (NCR)", new[] { "Caloocan", "Las Pinas", "Makati", "Malabon", "Mandaluyong", "Manila", "Marikina", "Muntinlupa", "Navotas", "Paranaque", "Pasay", "Pasig", "Pateros", "Quezon City", "San Juan", "Taguig", "Valenzuela" } },
                { "Cavite", new[] { "Bacoor", "Cavite City", "Dasmarinas", "General Trias", "Imus", "Silang", "Tagaytay", "Tanza", "Trece Martires" } },
                { "Laguna", new[] { "Binan", "Cabuyao", "Calamba", "Los Banos", "San Pablo", "San Pedro", "Santa Rosa" } },
                { "Batangas", new[] { "Batangas City", "Lipa", "Nasugbu", "Rosario", "Santo Tomas", "Tanauan" } },
                { "Rizal", new[] { "Antipolo", "Binangonan", "Cainta", "Rodriguez", "San Mateo", "Taytay" } },
                { "Bulacan", new[] { "Baliwag", "Bocaue", "Guiguinto", "Malolos", "Marilao", "Meycauayan", "Plaridel", "San Jose del Monte", "Santa Maria" } },
                { "Pampanga", new[] { "Angeles", "Apalit", "Guagua", "Lubao", "Mabalacat", "Mexico", "San Fernando" } },
                { "Nueva Ecija", new[] { "Cabanatuan", "Gapan", "Palayan", "San Jose", "Science City of Munoz" } },
                { "Pangasinan", new[] { "Alaminos", "Dagupan", "Lingayen", "San Carlos", "Urdaneta" } },
                { "Benguet", new[] { "Baguio", "Itogon", "La Trinidad", "Tuba" } },
                { "Ilocos Norte", new[] { "Batac", "Laoag", "Pagudpud", "San Nicolas" } },
                { "Ilocos Sur", new[] { "Candon", "Narvacan", "Vigan" } },
                { "La Union", new[] { "Agoo", "Bauang", "San Fernando", "San Juan" } },
                { "Cagayan", new[] { "Aparri", "Tuguegarao" } },
                { "Isabela", new[] { "Cauayan", "Ilagan", "Santiago" } },
                { "Zambales", new[] { "Iba", "Olongapo", "Subic" } },
                { "Tarlac", new[] { "Capas", "Concepcion", "Paniqui", "Tarlac City" } },
                { "Bataan", new[] { "Balanga", "Dinalupihan", "Mariveles" } },
                { "Quezon", new[] { "Candelaria", "Lucena", "Sariaya", "Tayabas" } },
                { "Camarines Sur", new[] { "Iriga", "Naga", "Pili" } },
                { "Albay", new[] { "Daraga", "Legazpi", "Ligao", "Tabaco" } },
                { "Cebu", new[] { "Bogo", "Carcar", "Cebu City", "Consolacion", "Danao", "Lapu-Lapu", "Mandaue", "Naga", "Talisay", "Toledo" } },
                { "Bohol", new[] { "Dauis", "Panglao", "Tagbilaran", "Tubigon" } },
                { "Negros Occidental", new[] { "Bacolod", "Bago", "Cadiz", "Kabankalan", "Sagay", "San Carlos", "Silay", "Talisay" } },
                { "Negros Oriental", new[] { "Bais", "Bayawan", "Dumaguete", "Tanjay" } },
                { "Iloilo", new[] { "Iloilo City", "Oton", "Passi", "Pavia", "Santa Barbara" } },
                { "Aklan", new[] { "Kalibo", "Malay" } },
                { "Capiz", new[] { "Roxas City" } },
                { "Leyte", new[] { "Baybay", "Ormoc", "Palo", "Tacloban" } },
                { "Davao del Sur", new[] { "Davao City", "Digos", "Santa Cruz" } },
                { "Davao del Norte", new[] { "Panabo", "Samal", "Tagum" } },
                { "Misamis Oriental", new[] { "Cagayan de Oro", "El Salvador", "Gingoog" } },
                { "South Cotabato", new[] { "General Santos", "Koronadal", "Polomolok" } },
                { "Zamboanga del Sur", new[] { "Pagadian", "Zamboanga City" } },
                { "Bukidnon", new[] { "Malaybalay", "Valencia" } },
                { "Agusan del Norte", new[] { "Butuan", "Cabadbaran" } },
                { "Palawan", new[] { "Coron", "El Nido", "Puerto Princesa" } }
            };

        public AddressInputControl()
        {
            InitializeComponent();
            PopulateProvinces();
        }

        private void PopulateProvinces()
        {
            cboRegion.Items.Clear();
            foreach (string prov in PhProvincesAndCities.Keys)
            {
                cboRegion.Items.Add(prov);
            }
            if (cboRegion.Items.Count > 0)
            {
                cboRegion.SelectedIndex = 0;
            }
        }

        private void cboRegion_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selectedProvince = cboRegion.SelectedItem as string;
            cboCity.Items.Clear();
            if (!string.IsNullOrWhiteSpace(selectedProvince) && PhProvincesAndCities.TryGetValue(selectedProvince, out string[] cities))
            {
                cboCity.Items.AddRange(cities);
                if (cboCity.Items.Count > 0) cboCity.SelectedIndex = 0;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ComposedAddress
        {
            get
            {
                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(txtStreet.Text)) parts.Add(txtStreet.Text.Trim());
                string city = cboCity.SelectedItem as string ?? cboCity.Text;
                string region = cboRegion.SelectedItem as string ?? cboRegion.Text;
                if (!string.IsNullOrWhiteSpace(city)) parts.Add(city.Trim());
                if (!string.IsNullOrWhiteSpace(region)) parts.Add(region.Trim());
                if (!string.IsNullOrWhiteSpace(txtPostal.Text)) parts.Add(txtPostal.Text.Trim());
                return string.Join(", ", parts);
            }
        }

        public bool IsValid(bool required, out string error)
        {
            string city = cboCity.SelectedItem as string ?? cboCity.Text;
            string region = cboRegion.SelectedItem as string ?? cboRegion.Text;

            bool anyFilled = !string.IsNullOrWhiteSpace(txtStreet.Text) ||
                             !string.IsNullOrWhiteSpace(txtPostal.Text);

            if (!required && !anyFilled)
            {
                error = null;
                return true;
            }

            if (string.IsNullOrWhiteSpace(txtStreet.Text) ||
                string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(region))
            {
                error = "Please complete Street Address, Province/Region, and City/Municipality.";
                return false;
            }

            error = null;
            return true;
        }

        public void SetAddress(string raw)
        {
            txtStreet.Text = string.Empty;
            txtPostal.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(raw)) return;

            string[] parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToArray();

            if (parts.Length == 1)
            {
                txtStreet.Text = parts[0];
            }
            else if (parts.Length == 2)
            {
                txtStreet.Text = parts[0];
                SelectCityOrProvince(parts[1], null);
            }
            else if (parts.Length == 3)
            {
                txtStreet.Text = parts[0];
                SelectCityOrProvince(parts[1], parts[2]);
            }
            else if (parts.Length >= 4)
            {
                txtStreet.Text = string.Join(", ", parts.Take(parts.Length - 3));
                SelectCityOrProvince(parts[parts.Length - 3], parts[parts.Length - 2]);
                txtPostal.Text = parts[parts.Length - 1];
            }
        }

        private void SelectCityOrProvince(string city, string region)
        {
            if (!string.IsNullOrWhiteSpace(region))
            {
                int rIdx = cboRegion.FindStringExact(region);
                if (rIdx >= 0) cboRegion.SelectedIndex = rIdx;
                else
                {
                    cboRegion.Items.Add(region);
                    cboRegion.SelectedItem = region;
                }
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                int cIdx = cboCity.FindStringExact(city);
                if (cIdx >= 0) cboCity.SelectedIndex = cIdx;
                else
                {
                    cboCity.Items.Add(city);
                    cboCity.SelectedItem = city;
                }
            }
        }
    }
}
