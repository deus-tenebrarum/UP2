using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace prila
{
    public partial class PartnersPage : Page
    {
        private MainWindow _mainWindow;
        private List<PartnerViewModel> _allPartners;
        private List<string> _partnerTypes;

        public PartnersPage(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            LoadPartners();
            LoadPartnerTypes();
        }

        private void LoadPartnerTypes()
        {
            using (var context = new BazaDaHHblXEntities())
            {
                var typeIds = context.Partners
                    .Where(p => p.Partner_type != null)
                    .Select(p => p.Partner_type)
                    .Distinct()
                    .ToList();

                _partnerTypes = typeIds
                    .Select(t => GetPartnerTypeName(t))
                    .Distinct()
                    .OrderBy(t => t)
                    .ToList();

                FilterComboBox.Items.Clear();
                FilterComboBox.Items.Add(new ComboBoxItem { Content = "Все типы", IsSelected = true });
                foreach (var type in _partnerTypes)
                {
                    FilterComboBox.Items.Add(new ComboBoxItem { Content = type });
                }
            }
        }

        private void LoadPartners()
        {
            try
            {
                using (var context = new BazaDaHHblXEntities())
                {
                    var partnersData = context.Partners.ToList();
                    var salesData = context.Partners_Products.ToList();

                    _allPartners = partnersData.Select(p =>
                    {
                        var totalSales = salesData
                            .Where(pp => pp.Partner_id == p.id)
                            .Sum(pp => pp.Quantity ?? 0);

                        return new PartnerViewModel
                        {
                            Id = p.id,
                            Name = p.Partner_name ?? "Не указано",
                            Type = GetPartnerTypeName(p.Partner_type),
                            Director = p.Director ?? "Не указано",
                            Phone = p.Phone ?? "Не указано",
                            Email = p.Email ?? "Не указано",
                            Address = p.Adres ?? "Не указано",
                            INN = p.INN ?? "Не указано",
                            RatingValue = p.Rating,
                            RatingDisplay = p.Rating?.ToString() ?? "—",
                            TotalSales = totalSales,
                            TotalSalesDisplay = $"Продажи: {totalSales:N0} шт.",
                            Discount = CalculateDiscount(totalSales)
                        };
                    }).ToList();

                    ApplyFiltersAndSort();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetPartnerTypeName(int? typeId)
        {
            if (!typeId.HasValue) return "Не указано";

            // Типы партнёров согласно ТЗ
            switch (typeId.Value)
            {
                case 1: return "Розничный магазин";
                case 2: return "Оптовый магазин";
                case 3: return "Интернет-магазин";
                case 4: return "Компания по продаже товаров";
                case 5: return "Компания по оказанию услуг";
                default: return $"Тип {typeId.Value}";
            }
        }


        private string CalculateDiscount(int totalSales)
        {
            // Скидки по объёму продаж согласно ТЗ
            if (totalSales < 10000) return "0%";
            if (totalSales < 50000) return "5%";
            if (totalSales < 300000) return "10%";
            return "15%";
        }

        private int GetDiscountValue(string discount)
        {
            return int.Parse(discount.Replace("%", ""));
        }

        private void ApplyFiltersAndSort()
        {
            if (_allPartners == null) return;

            var filtered = _allPartners.AsEnumerable();

            // Фильтр по типу
            if (FilterComboBox.SelectedItem is ComboBoxItem filterItem)
            {
                var filterText = filterItem.Content.ToString();
                if (filterText != "Все типы")
                {
                    filtered = filtered.Where(p => p.Type == filterText);
                }
            }

            // Поиск по названию
            var searchText = SearchTextBox?.Text?.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(p =>
                    p.Name.ToLower().Contains(searchText) ||
                    p.Director.ToLower().Contains(searchText) ||
                    p.Phone.ToLower().Contains(searchText) ||
                    p.Email.ToLower().Contains(searchText));
            }

            // Сортировка
            if (SortComboBox.SelectedItem is ComboBoxItem sortItem)
            {
                var sortText = sortItem.Content.ToString();
                switch (sortText)
                {
                    case "По названию":
                        filtered = filtered.OrderBy(p => p.Name);
                        break;
                    case "По рейтингу ↓":
                        filtered = filtered.OrderByDescending(p => p.RatingValue ?? 0);
                        break;
                    case "По рейтингу ↑":
                        filtered = filtered.OrderBy(p => p.RatingValue ?? 0);
                        break;
                    case "По скидке ↓":
                        filtered = filtered.OrderByDescending(p => GetDiscountValue(p.Discount));
                        break;
                }
            }

            var result = filtered.ToList();
            PartnersItemsControl.ItemsSource = result;

            // Обновляем счётчик
            CountLabel.Text = $"Найдено: {result.Count}";
            EmptyMessage.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void PartnerCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is int partnerId)
            {
                using (var context = new BazaDaHHblXEntities())
                {
                    var partner = context.Partners.FirstOrDefault(p => p.id == partnerId);
                    if (partner != null)
                    {
                        _mainWindow.NavigateToEditPartner(partner);
                    }
                }
            }
        }
    }

    // ViewModel для отображения партнёра
    public class PartnerViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Director { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string INN { get; set; }
        public int? RatingValue { get; set; }
        public string RatingDisplay { get; set; }
        public int TotalSales { get; set; }
        public string TotalSalesDisplay { get; set; }
        public string Discount { get; set; }
    }
}
