
using Microsoft.Data.SqlClient;

namespace Lab10_BookShop;

public partial class Page2 : ContentPage
{
    public static List<Book> BuyBooks = new List<Book>();

    string connectionString =
        @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BookShopDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=True";

    public Page2()
    {
        InitializeComponent();
        RefreshCart();
    }

    public Page2(Book bk) : this()
    {
        bool exists = BuyBooks.Any(b => b.Id == bk.Id);

        if (!exists)
        {
            BuyBooks.Add(bk);
        }

        RefreshCart();
    }

    private void RefreshCart()
    {
        myListView.ItemsSource = null;
        myListView.ItemsSource = BuyBooks;
    }

    private void myListView_ItemSelected(
        object sender,
        SelectedItemChangedEventArgs e)
    {
        if (e.SelectedItem is Book selectedBook)
        {
            selectedBook.quant++;

            RefreshCart();
            myListView.SelectedItem = null;
        }
    }

    private async void Categories_Clicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }

    private async void Button_Clicked(
        object sender,
        EventArgs e)
    {
        if (BuyBooks.Count == 0)
        {
            await DisplayAlert("Alert", "Cart is empty", "OK");
            return;
        }

        try
        {
            using SqlConnection con =
                new SqlConnection(connectionString);

            await con.OpenAsync();

            using SqlTransaction transaction = con.BeginTransaction();

            try
            {
                string customerName =
                    Preferences.Get("Name", "Guest");

                int total = 0;

                // Create order
                string orderSql = @"
                    INSERT INTO bookorder
                    (custname, orderdate, total)
                    OUTPUT INSERTED.Id
                    VALUES (@name, @date, 0)";

                using SqlCommand orderCmd =
                    new SqlCommand(orderSql, con, transaction);

                orderCmd.Parameters.AddWithValue(
                    "@name", customerName);

                orderCmd.Parameters.AddWithValue(
                    "@date", DateTime.Today);

                int orderId = Convert.ToInt32(
                    await orderCmd.ExecuteScalarAsync());

                foreach (Book book in BuyBooks)
                {
                    if (book.quant <= 0)
                        throw new Exception("Invalid book quantity.");

                    // Check available stock
                    string stockSql = @"
                        SELECT bookquantity
                        FROM book
                        WHERE Id = @id";

                    using SqlCommand stockCmd =
                        new SqlCommand(stockSql, con, transaction);

                    stockCmd.Parameters.AddWithValue(
                        "@id", book.Id);

                    object stockResult =
                        await stockCmd.ExecuteScalarAsync();

                    if (stockResult == null)
                        throw new Exception(
                            $"Book not found: {book.Title}");

                    int stock = Convert.ToInt32(stockResult);

                    if (book.quant > stock)
                    {
                        throw new Exception(
                            $"Not enough stock for {book.Title}. Available stock: {stock}");
                    }

                    // Save order details
                    string detailSql = @"
                        INSERT INTO orderline
                        (itemname, itemquant, itemprice, orderid)
                        VALUES
                        (@title, @quantity, @price, @orderId)";

                    using SqlCommand detailCmd =
                        new SqlCommand(detailSql, con, transaction);

                    detailCmd.Parameters.AddWithValue(
                        "@title", book.Title);

                    detailCmd.Parameters.AddWithValue(
                        "@quantity", book.quant);

                    detailCmd.Parameters.AddWithValue(
                        "@price", book.Price);

                    detailCmd.Parameters.AddWithValue(
                        "@orderId", orderId);

                    await detailCmd.ExecuteNonQueryAsync();

                    // Decrease stock
                    string updateSql = @"
                        UPDATE book
                        SET bookquantity = bookquantity - @quantity
                        WHERE Id = @id
                        AND bookquantity >= @quantity";

                    using SqlCommand updateCmd =
                        new SqlCommand(updateSql, con, transaction);

                    updateCmd.Parameters.AddWithValue(
                        "@quantity", book.quant);

                    updateCmd.Parameters.AddWithValue(
                        "@id", book.Id);

                    int rowsAffected =
                        await updateCmd.ExecuteNonQueryAsync();

                    if (rowsAffected == 0)
                    {
                        throw new Exception(
                            $"Stock update failed for {book.Title}");
                    }

                    total += book.quant * book.Price;
                }

                // Update order total
                string totalSql = @"
                    UPDATE bookorder
                    SET total = @total
                    WHERE Id = @id";

                using SqlCommand totalCmd =
                    new SqlCommand(totalSql, con, transaction);

                totalCmd.Parameters.AddWithValue("@total", total);
                totalCmd.Parameters.AddWithValue("@id", orderId);

                await totalCmd.ExecuteNonQueryAsync();

                // Save all changes
                transaction.Commit();

                BuyBooks.Clear();
                RefreshCart();

                await DisplayAlert(
                    "Success",
                    $"Purchase completed successfully!\nTotal: {total} SR",
                    "OK");

                await Navigation.PopToRootAsync();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
