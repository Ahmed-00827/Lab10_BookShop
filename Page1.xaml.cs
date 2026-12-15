
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab10_BookShop;

public partial class Page1 : ContentPage
{
    private readonly List<BookCata> BookC = new();

    private List<Book> currentBooks = new();

    private readonly string connectionString =
        @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BookShopDB;Integrated Security=True;Encrypt=False;TrustServerCertificate=True";

    public Page1()
    {
        InitializeComponent();

        BookC.Add(new BookCata
        {
            cataTitle = "Religious Books",
            ImageUrl = "",
            cata = 1
        });

        BookC.Add(new BookCata
        {
            cataTitle = "Mystery & Crime",
            ImageUrl = "",
            cata = 2
        });

        BookC.Add(new BookCata
        {
            cataTitle = "Classic Literature",
            ImageUrl = "",
            cata = 3
        });

        colView.ItemsSource = BookC;
    }

    // Load books according to selected category
    private async void OnCollectionViewSelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not BookCata current)
            return;

        currentBooks.Clear();
        myBooksView.SelectedItems.Clear();
        myBooksView.ItemsSource = null;
        lblSelectedCount.Text = "0 selected";

        try
        {
            using SqlConnection con =
                new SqlConnection(connectionString);

            await con.OpenAsync();

            string sql = @"
                SELECT Id, title, price, image, description, bookquantity
                FROM book
                WHERE cata = @cata
                ORDER BY Id";

            using SqlCommand cmd = new SqlCommand(sql, con);

            cmd.Parameters.AddWithValue("@cata", current.cata);

            using SqlDataReader reader =
                await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                currentBooks.Add(new Book
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["title"]?.ToString() ?? "",
                    Price = Convert.ToInt32(reader["price"]),
                    ImageUrl = reader["image"]?.ToString() ?? "",
                    info = reader["description"]?.ToString() ?? "",
                    Stock = Convert.ToInt32(reader["bookquantity"]),
                    quant = 1
                });
            }

            myBooksView.ItemsSource = currentBooks;

            if (currentBooks.Count == 0)
            {
                await DisplayAlert(
                    "Books",
                    "No books found in this category.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Database Error",
                ex.Message,
                "OK");
        }

        colView.SelectedItem = null;
    }

    // Update selected books count
    private void Books_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        int count = myBooksView.SelectedItems.Count;
        lblSelectedCount.Text = $"{count} selected";
    }

    // Increase book quantity
    private async void IncreaseQuantity_Clicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not Book book)
            return;

        if (book.quant < book.Stock)
        {
            book.quant++;
            RefreshBooksView();
        }
        else
        {
            await DisplayAlert(
                "Stock",
                $"Only {book.Stock} book(s) are available.",
                "OK");
        }
    }

    // Decrease book quantity
    private void DecreaseQuantity_Clicked(
        object sender,
        EventArgs e)
    {
        if (sender is Button button &&
            button.BindingContext is Book book)
        {
            if (book.quant > 1)
            {
                book.quant--;
                RefreshBooksView();
            }
        }
    }

    // Refresh books and preserve selected items
    private void RefreshBooksView()
    {
        var selectedBooks =
            myBooksView.SelectedItems.Cast<Book>().ToList();

        myBooksView.ItemsSource = null;
        myBooksView.ItemsSource = currentBooks;

        foreach (Book book in selectedBooks)
        {
            myBooksView.SelectedItems.Add(book);
        }
    }

    // Add selected books to cart
    private async void AddSelectedToCart_Clicked(
        object sender,
        EventArgs e)
    {
        var selectedBooks =
            myBooksView.SelectedItems.Cast<Book>().ToList();

        if (selectedBooks.Count == 0)
        {
            await DisplayAlert(
                "Cart",
                "Please select at least one book.",
                "OK");

            return;
        }

        // Validate all selected quantities before adding anything
        foreach (Book selectedBook in selectedBooks)
        {
            Book existingBook =
                Page2.BuyBooks.FirstOrDefault(
                    b => b.Id == selectedBook.Id);

            int cartQuantity = existingBook?.quant ?? 0;
            int requestedQuantity = cartQuantity + selectedBook.quant;

            if (requestedQuantity > selectedBook.Stock)
            {
                await DisplayAlert(
                    "Not Enough Stock",
                    $"The available stock for {selectedBook.Title} is {selectedBook.Stock}. " +
                    $"You already have {cartQuantity} in your cart.",
                    "OK");

                return;
            }
        }

        // Add books or increase existing cart quantities
        foreach (Book selectedBook in selectedBooks)
        {
            Book existingBook =
                Page2.BuyBooks.FirstOrDefault(
                    b => b.Id == selectedBook.Id);

            if (existingBook != null)
            {
                existingBook.quant += selectedBook.quant;
            }
            else
            {
                Page2.BuyBooks.Add(new Book
                {
                    Id = selectedBook.Id,
                    Title = selectedBook.Title,
                    Price = selectedBook.Price,
                    ImageUrl = selectedBook.ImageUrl,
                    info = selectedBook.info,
                    Stock = selectedBook.Stock,
                    quant = selectedBook.quant
                });
            }

            selectedBook.quant = 1;
        }

        myBooksView.SelectedItems.Clear();

        RefreshBooksView();

        lblSelectedCount.Text = "0 selected";

        await DisplayAlert(
            "Success",
            $"{selectedBooks.Count} book(s) added to your cart.",
            "OK");
    }

    // Open shopping cart
    private async void OpenCart_Clicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PushAsync(new Page2());
    }
}
