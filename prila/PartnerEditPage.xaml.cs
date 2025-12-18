using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace prila
{
    public partial class PartnerEditPage : Page
    {
        private MainWindow _mainWindow;
        private Partners _partner;
        private bool _isEditMode;

        public PartnerEditPage(MainWindow mainWindow, Partners partner)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _partner = partner;
            _isEditMode = partner != null;

            if (_isEditMode)
            {
                LoadPartnerData();
                BtnDelete.Visibility = Visibility.Visible;
                DiscountInfoPanel.Visibility = Visibility.Visible;
                LoadDiscountInfo();
            }
        }

        private void LoadPartnerData()
        {
            if (_partner == null) return;

            // Тип партнёра
            foreach (ComboBoxItem item in TypeComboBox.Items)
            {
                if (item.Tag != null && int.TryParse(item.Tag.ToString(), out int tag))
                {
                    if (tag == _partner.Partner_type)
                    {
                        TypeComboBox.SelectedItem = item;
                        break;
                    }
                }
            }

            NameTextBox.Text = _partner.Partner_name ?? "";
            DirectorTextBox.Text = _partner.Director ?? "";
            INNTextBox.Text = _partner.INN ?? "";
            PhoneTextBox.Text = _partner.Phone ?? "";
            EmailTextBox.Text = _partner.Email ?? "";
            AddressTextBox.Text = _partner.Adres ?? "";
            RatingTextBox.Text = _partner.Rating?.ToString() ?? "";
        }

        private void LoadDiscountInfo()
        {
            if (_partner == null) return;

            try
            {
                using (var context = new BazaDaHHblXEntities())
                {
                    var totalSales = context.Partners_Products
                        .Where(pp => pp.Partner_id == _partner.id)
                        .Sum(pp => (int?)pp.Quantity) ?? 0;

                    var discount = CalculateDiscount(totalSales);
                    DiscountLabel.Text = discount;
                    SalesLabel.Text = $"Продажи: {totalSales:N0} шт.";
                }
            }
            catch
            {
                DiscountLabel.Text = "—";
                SalesLabel.Text = "Нет данных";
            }
        }

        private string CalculateDiscount(int totalSales)
        {
            if (totalSales < 10000) return "0%";
            if (totalSales < 50000) return "5%";
            if (totalSales < 300000) return "10%";
            return "15%";
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.NavigateToPartners();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (!ValidateForm())
            {
                return;
            }

            try
            {
                using (var context = new BazaDaHHblXEntities())
                {
                    Partners partnerToSave;

                    if (_isEditMode)
                    {
                        partnerToSave = context.Partners.FirstOrDefault(p => p.id == _partner.id);
                        if (partnerToSave == null)
                        {
                            MessageBox.Show("Партнёр не найден в базе данных.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }
                    else
                    {
                        partnerToSave = new Partners();
                        context.Partners.Add(partnerToSave);
                    }

                    // Заполняем данные
                    if (TypeComboBox.SelectedItem is ComboBoxItem selectedType && selectedType.Tag != null)
                    {
                        partnerToSave.Partner_type = int.Parse(selectedType.Tag.ToString());
                    }

                    partnerToSave.Partner_name = NameTextBox.Text.Trim();
                    partnerToSave.Director = DirectorTextBox.Text.Trim();
                    partnerToSave.INN = INNTextBox.Text.Trim();
                    partnerToSave.Phone = PhoneTextBox.Text.Trim();
                    partnerToSave.Email = EmailTextBox.Text.Trim();
                    partnerToSave.Adres = AddressTextBox.Text.Trim();

                    if (int.TryParse(RatingTextBox.Text.Trim(), out int rating))
                    {
                        partnerToSave.Rating = Math.Max(0, Math.Min(100, rating));
                    }
                    else
                    {
                        partnerToSave.Rating = null;
                    }

                    context.SaveChanges();

                    MessageBox.Show(_isEditMode ? "Партнёр успешно обновлён!" : "Партнёр успешно добавлен!",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                    _mainWindow.NavigateToPartners();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_partner == null) return;

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить партнёра \"{_partner.Partner_name}\"?\n\nЭто действие нельзя отменить.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using (var context = new BazaDaHHblXEntities())
                {
                    var partnerToDelete = context.Partners.FirstOrDefault(p => p.id == _partner.id);
                    if (partnerToDelete != null)
                    {
                        // Удаляем связанные записи о продажах
                        var relatedSales = context.Partners_Products
                            .Where(pp => pp.Partner_id == _partner.id)
                            .ToList();
                        context.Partners_Products.RemoveRange(relatedSales);

                        // Удаляем партнёра
                        context.Partners.Remove(partnerToDelete);
                        context.SaveChanges();

                        MessageBox.Show("Партнёр успешно удалён!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        _mainWindow.NavigateToPartners();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            // Проверка типа партнёра
            if (TypeComboBox.SelectedItem == null)
            {
                ShowValidationError("Выберите тип партнёра");
                TypeComboBox.Focus();
                return false;
            }

            // Проверка наименования
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                ShowValidationError("Введите наименование компании");
                NameTextBox.Focus();
                return false;
            }

            // Проверка директора
            if (string.IsNullOrWhiteSpace(DirectorTextBox.Text))
            {
                ShowValidationError("Введите ФИО директора");
                DirectorTextBox.Focus();
                return false;
            }

            // Проверка ИНН
            var inn = INNTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(inn))
            {
                ShowValidationError("Введите ИНН");
                INNTextBox.Focus();
                return false;
            }

            if (inn.Length != 10 && inn.Length != 12)
            {
                ShowValidationError("ИНН должен содержать 10 или 12 цифр");
                INNTextBox.Focus();
                return false;
            }

            if (!inn.All(char.IsDigit))
            {
                ShowValidationError("ИНН должен содержать только цифры");
                INNTextBox.Focus();
                return false;
            }

            // Проверка телефона
            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
            {
                ShowValidationError("Введите телефон");
                PhoneTextBox.Focus();
                return false;
            }

            // Проверка адреса
            if (string.IsNullOrWhiteSpace(AddressTextBox.Text))
            {
                ShowValidationError("Введите юридический адрес");
                AddressTextBox.Focus();
                return false;
            }

            // Проверка рейтинга (если указан)
            if (!string.IsNullOrWhiteSpace(RatingTextBox.Text))
            {
                if (!int.TryParse(RatingTextBox.Text.Trim(), out int rating) || rating < 0 || rating > 100)
                {
                    ShowValidationError("Рейтинг должен быть числом от 0 до 100");
                    RatingTextBox.Focus();
                    return false;
                }
            }

            return true;
        }

        private void ShowValidationError(string message)
        {
            MessageBox.Show(message, "Ошибка валидации",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

