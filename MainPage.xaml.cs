
using Microsoft.Data.SqlClient;

namespace Lab10_BookShop;

public partial class MainPage : ContentPage
{
    private readonly string connectionString =
        @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BookShopDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=True";

    public MainPage()
    {
        InitializeComponent();

        if (Preferences.ContainsKey("Name") &&
            Preferences.ContainsKey("Pass"))
        {
            Navigation.PushAsync(new Page1());
        }
    }

    private async void Button_Click(object sender, EventArgs e)
    {
        string username = txt1.Text?.Trim() ?? "";
        string password = txt2.Text ?? "";

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Alert", "Enter username and password", "OK");
            return;
        }

        try
        {
            using SqlConnection con = new SqlConnection(connectionString);

            string sql = @"
                SELECT COUNT(*)
                FROM dbo.usertable
                WHERE username = @username
                AND userpass = @password";

            using SqlCommand cmd = new SqlCommand(sql, con);

            cmd.Parameters.AddWithValue("@username", username);
            cmd.Parameters.AddWithValue("@password", password);

            await con.OpenAsync();

            int result = Convert.ToInt32(
                await cmd.ExecuteScalarAsync());

            if (result > 0)
            {
                Preferences.Set("Name", username);
                Preferences.Set("Pass", password);

                await Navigation.PushAsync(new Page1());
            }
            else
            {
                await DisplayAlert(
                    "Alert",
                    "Wrong username or password",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
