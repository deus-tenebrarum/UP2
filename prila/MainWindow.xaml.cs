using System.Windows;

namespace prila
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new PartnersPage(this));
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new PartnerEditPage(this, null));
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new PartnersPage(this));
        }

        public void NavigateToPartners()
        {
            PageTitle.Text = "Партнёры";
            BtnAdd.Visibility = Visibility.Visible;
            MainFrame.Navigate(new PartnersPage(this));
        }

        public void NavigateToEditPartner(Partners partner)
        {
            PageTitle.Text = partner == null ? "Новый партнёр" : "Редактирование партнёра";
            BtnAdd.Visibility = Visibility.Collapsed;
            MainFrame.Navigate(new PartnerEditPage(this, partner));
        }

        public void SetPageTitle(string title)
        {
            PageTitle.Text = title;
        }
    }
}
