using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Text;

namespace SimpleLibraryApp;

// ════════════════════════════════════════════════════
//  BORROW RECORD
// ════════════════════════════════════════════════════
public class BorrowRecord
{
	public string BorrowerName { get; set; } = "";
	public string BorrowerPhone { get; set; } = "";
	public string BorrowerAddress { get; set; } = "";
	public string BorrowDate { get; set; } = "";
	public string DueDate { get; set; } = "";
	public int AllowedDays { get; set; } = 7;
	public string ReturnedDate { get; set; } = "";

	public int OverdueDays
	{
		get
		{
			if (!string.IsNullOrEmpty(ReturnedDate)) return 0;
			if (!DateTime.TryParse(DueDate, out var due)) return 0;
			int d = (DateTime.Today - due.Date).Days;
			return d > 0 ? d : 0;
		}
	}

	public int FineAmount => OverdueDays * 500;

	public int DaysLeft
	{
		get
		{
			if (!string.IsNullOrEmpty(ReturnedDate)) return 0;
			if (!DateTime.TryParse(DueDate, out var due)) return 0;
			int d = (due.Date - DateTime.Today).Days;
			return d > 0 ? d : 0;
		}
	}
}

// ════════════════════════════════════════════════════
//  BOOK MODEL
// ════════════════════════════════════════════════════
public class Book : INotifyPropertyChanged
{
	private string _statusText = "1 Available";
	private string _statusColor = "#22c55e";
	private string _activeBorrowersSummary = "";
	private bool _hasActiveBorrowers = false;

	public string Title { get; set; } = "";
	public string Author { get; set; } = "";
	public string ISBN { get; set; } = "";
	public string Category { get; set; } = "General";
	public string AddedDate { get; set; } = "";
	public int Copies { get; set; } = 1;
	public int BorrowedCount { get; set; } = 0;
	public List<BorrowRecord> Borrows { get; set; } = new();

	public string StatusText
	{
		get => _statusText;
		set { _statusText = value; OnPropertyChanged(); }
	}
	public string StatusColor
	{
		get => _statusColor;
		set { _statusColor = value; OnPropertyChanged(); }
	}
	public string ActiveBorrowersSummary
	{
		get => _activeBorrowersSummary;
		set { _activeBorrowersSummary = value; OnPropertyChanged(); }
	}
	public bool HasActiveBorrowers
	{
		get => _hasActiveBorrowers;
		set { _hasActiveBorrowers = value; OnPropertyChanged(); }
	}

	public event PropertyChangedEventHandler? PropertyChanged;
	protected void OnPropertyChanged(
		[System.Runtime.CompilerServices.CallerMemberName] string? n = null)
		=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

// ════════════════════════════════════════════════════
//  BORROW FORM PAGE
// ════════════════════════════════════════════════════
public class BorrowFormPage : ContentPage
{
	public string BorrowerName { get; private set; } = "";
	public string BorrowerPhone { get; private set; } = "";
	public string BorrowerAddress { get; private set; } = "";
	public int AllowedDays { get; private set; } = 7;
	public bool Confirmed { get; private set; } = false;

	readonly Entry _nameEntry = new() { Placeholder = "Full Name *", BackgroundColor = Colors.White };
	readonly Entry _phoneEntry = new() { Placeholder = "Phone Number *", Keyboard = Keyboard.Telephone, BackgroundColor = Colors.White };
	readonly Entry _addressEntry = new() { Placeholder = "Address *", BackgroundColor = Colors.White };
	readonly Entry _daysEntry = new() { Placeholder = "Return within how many days? (e.g. 7)", Keyboard = Keyboard.Numeric, BackgroundColor = Colors.White };

	public BorrowFormPage(string bookTitle)
	{
		Title = "Borrow Book";
		BackgroundColor = Color.FromArgb("#F0F4F8");

		var confirmBtn = new Button { Text = "Confirm Borrow", BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White, CornerRadius = 12, HeightRequest = 50, FontAttributes = FontAttributes.Bold, FontSize = 16 };
		var cancelBtn = new Button { Text = "Cancel", BackgroundColor = Color.FromArgb("#EF4444"), TextColor = Colors.White, CornerRadius = 12, HeightRequest = 50, FontSize = 16 };
		confirmBtn.Clicked += OnConfirm;
		cancelBtn.Clicked += async (s, e) => await Navigation.PopModalAsync();

		var btnGrid = new Grid { ColumnSpacing = 10 };
		btnGrid.ColumnDefinitions.Add(new ColumnDefinition());
		btnGrid.ColumnDefinitions.Add(new ColumnDefinition());
		btnGrid.Children.Add(confirmBtn); Grid.SetColumn(confirmBtn, 0);
		btnGrid.Children.Add(cancelBtn); Grid.SetColumn(cancelBtn, 1);

		Content = new ScrollView
		{
			Content = new VerticalStackLayout
			{
				Padding = 24,
				Spacing = 14,
				Children =
				{
					new Label { Text = $"📖 Borrowing: {bookTitle}", FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1E293B"), Margin = new Thickness(0,0,0,6) },
					Lbl("👤 Borrower Name"),    Frm(_nameEntry),
					Lbl("📞 Phone Number"),     Frm(_phoneEntry),
					Lbl("🏠 Address"),          Frm(_addressEntry),
					Lbl("📅 Return Period (days)"), Frm(_daysEntry),
					new Label { Text = "⚠️ Fine: Rs. 500 per day after due date", FontSize = 12, TextColor = Color.FromArgb("#DC2626"), FontAttributes = FontAttributes.Bold },
					btnGrid
				}
			}
		};
	}

	static Label Lbl(string t) => new Label { Text = t, FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#374151") };
	static Frame Frm(View v) => new Frame { BorderColor = Color.FromArgb("#D1D5DB"), CornerRadius = 10, Padding = new Thickness(8, 4), HasShadow = false, BackgroundColor = Colors.White, Content = v };

	async void OnConfirm(object? sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(_nameEntry.Text)) { await DisplayAlert("Error", "Name is required.", "OK"); return; }
		if (string.IsNullOrWhiteSpace(_phoneEntry.Text)) { await DisplayAlert("Error", "Phone is required.", "OK"); return; }
		if (string.IsNullOrWhiteSpace(_addressEntry.Text)) { await DisplayAlert("Error", "Address is required.", "OK"); return; }
		int days = int.TryParse(_daysEntry.Text, out int d) && d > 0 ? d : 7;
		BorrowerName = _nameEntry.Text.Trim(); BorrowerPhone = _phoneEntry.Text.Trim();
		BorrowerAddress = _addressEntry.Text.Trim(); AllowedDays = days; Confirmed = true;
		await Navigation.PopModalAsync();
	}
}

// ════════════════════════════════════════════════════
//  DASHBOARD DETAIL PAGE
// ════════════════════════════════════════════════════
public class DashboardDetailPage : ContentPage
{
	public DashboardDetailPage(string title, string content, Color headerColor)
	{
		Title = title;
		BackgroundColor = Color.FromArgb("#F0F4F8");

		var closeBtn = new Button
		{
			Text = "Close",
			BackgroundColor = Color.FromArgb("#64748B"),
			TextColor = Colors.White,
			CornerRadius = 10,
			HeightRequest = 44,
			Margin = new Thickness(20, 0, 20, 20)
		};
		closeBtn.Clicked += async (s, e) => await Navigation.PopModalAsync();

		Content = new VerticalStackLayout
		{
			Children =
			{
				new Frame
				{
					BackgroundColor = headerColor,
					CornerRadius = 0,
					Padding = new Thickness(20, 40, 20, 20),
					HasShadow = false,
					Content = new Label
					{
						Text = title,
						FontSize = 22,
						FontAttributes = FontAttributes.Bold,
						TextColor = Colors.White
					}
				},
				new ScrollView
				{
					Margin = new Thickness(0, 0, 0, 0),
					Content = new VerticalStackLayout
					{
						Padding = new Thickness(20, 16),
						Children =
						{
							new Label
							{
								Text = content,
								FontSize = 14,
								TextColor = Color.FromArgb("#1E293B"),
								LineBreakMode = LineBreakMode.WordWrap
							}
						}
					}
				},
				closeBtn
			}
		};
	}
}

// ════════════════════════════════════════════════════
//  MAIN PAGE
// ════════════════════════════════════════════════════
public partial class MainPage : ContentPage
{
	ObservableCollection<Book> books = new();
	ObservableCollection<Book> allBooks = new();

	static readonly string SavePath = Path.Combine(FileSystem.AppDataDirectory, "library_data.json");

	public MainPage()
	{
		InitializeComponent();
		booksCollection.ItemsSource = books;
		LoadData();
	}

	// ── SAVE / LOAD ──────────────────────────────────
	void SaveData()
	{
		try { File.WriteAllText(SavePath, JsonSerializer.Serialize(allBooks.ToList())); } catch { }
	}

	void LoadData()
	{
		try
		{
			if (!File.Exists(SavePath)) return;
			var loaded = JsonSerializer.Deserialize<List<Book>>(File.ReadAllText(SavePath));
			if (loaded == null) return;
			foreach (var b in loaded)
			{
				b.StatusText = b.Copies > 0 ? $"{b.Copies} Available" : "Not Available";
				b.StatusColor = b.Copies > 0 ? "#22c55e" : "#ef4444";
				RefreshBorrowerSummary(b);
				allBooks.Add(b); books.Add(b);
			}
			UpdateStats();
		}
		catch { }
	}

	// ── DASHBOARD TAPS ───────────────────────────────
	private async void OnTotalTitlesTapped(object? sender, EventArgs e)
	{
		var sb = new StringBuilder();
		sb.AppendLine($"Total unique book titles: {allBooks.Count}\n");
		foreach (var b in allBooks)
			sb.AppendLine($"📚 {b.Title}\n   ✍ {b.Author}  |  🏷 {b.Category}\n   Copies: {b.Copies + b.BorrowedCount}\n");

		var page = new DashboardDetailPage("📚 All Book Titles", sb.ToString(), Color.FromArgb("#1565C0"));
		await Navigation.PushModalAsync(page);
	}

	private async void OnTotalCopiesTapped(object? sender, EventArgs e)
	{
		var sb = new StringBuilder();
		int total = allBooks.Sum(b => b.Copies + b.BorrowedCount);
		sb.AppendLine($"Total physical copies in library: {total}\n");
		foreach (var b in allBooks)
		{
			sb.AppendLine($"📖 {b.Title}");
			sb.AppendLine($"   Available: {b.Copies}  |  Borrowed: {b.BorrowedCount}  |  Total: {b.Copies + b.BorrowedCount}");
			sb.AppendLine();
		}

		var page = new DashboardDetailPage("🗂 Copy Breakdown", sb.ToString(), Color.FromArgb("#7C3AED"));
		await Navigation.PushModalAsync(page);
	}

	private async void OnAvailableTapped(object? sender, EventArgs e)
	{
		var available = allBooks.Where(b => b.Copies > 0).ToList();
		var sb = new StringBuilder();
		sb.AppendLine($"Books with copies available: {available.Count}\n");
		foreach (var b in available)
			sb.AppendLine($"✅ {b.Title}\n   {b.Copies} cop{(b.Copies == 1 ? "y" : "ies")} available\n");

		var page = new DashboardDetailPage("✅ Available Books", sb.ToString(), Color.FromArgb("#22c55e"));
		await Navigation.PushModalAsync(page);
	}

	private async void OnBorrowedTapped(object? sender, EventArgs e)
	{
		var sb = new StringBuilder();
		var activeBorrows = allBooks
			.SelectMany(b => b.Borrows.Where(r => string.IsNullOrEmpty(r.ReturnedDate))
				.Select(r => new { Book = b, Record = r }))
			.ToList();

		sb.AppendLine($"Total currently borrowed: {activeBorrows.Count}\n");
		foreach (var item in activeBorrows)
		{
			string fineInfo = item.Record.FineAmount > 0
				? $"⚠️ Fine: Rs. {item.Record.FineAmount} ({item.Record.OverdueDays}d late)"
				: $"✅ {item.Record.DaysLeft} day(s) left";
			sb.AppendLine($"📖 {item.Book.Title}");
			sb.AppendLine($"   👤 {item.Record.BorrowerName}");
			sb.AppendLine($"   📞 {item.Record.BorrowerPhone}");
			sb.AppendLine($"   🏠 {item.Record.BorrowerAddress}");
			sb.AppendLine($"   📅 Borrowed: {item.Record.BorrowDate}");
			sb.AppendLine($"   🗓 Due: {item.Record.DueDate}");
			sb.AppendLine($"   {fineInfo}");
			sb.AppendLine();
		}

		var page = new DashboardDetailPage("📖 Currently Borrowed", sb.ToString(), Color.FromArgb("#f97316"));
		await Navigation.PushModalAsync(page);
	}

	private async void OnUnavailableTapped(object? sender, EventArgs e)
	{
		var unavail = allBooks.Where(b => b.Copies == 0).ToList();
		var sb = new StringBuilder();
		sb.AppendLine($"Books with 0 copies available: {unavail.Count}\n");
		foreach (var b in unavail)
		{
			sb.AppendLine($"❌ {b.Title}  ({b.BorrowedCount} borrowed)");
			foreach (var r in b.Borrows.Where(r => string.IsNullOrEmpty(r.ReturnedDate)))
				sb.AppendLine($"   👤 {r.BorrowerName} — due {r.DueDate}");
			sb.AppendLine();
		}

		var page = new DashboardDetailPage("❌ Unavailable Books", sb.ToString(), Color.FromArgb("#EF4444"));
		await Navigation.PushModalAsync(page);
	}

	private async void OnFineTapped(object? sender, EventArgs e)
	{
		var overdue = allBooks
			.SelectMany(b => b.Borrows.Where(r => string.IsNullOrEmpty(r.ReturnedDate) && r.OverdueDays > 0)
				.Select(r => new { Book = b, Record = r }))
			.ToList();

		var sb = new StringBuilder();
		int totalFine = overdue.Sum(x => x.Record.FineAmount);
		sb.AppendLine($"Total fine due: Rs. {totalFine}");
		sb.AppendLine($"Overdue borrowers: {overdue.Count}\n");

		foreach (var item in overdue.OrderByDescending(x => x.Record.FineAmount))
		{
			sb.AppendLine($"⚠️ {item.Book.Title}");
			sb.AppendLine($"   👤 {item.Record.BorrowerName}");
			sb.AppendLine($"   📞 {item.Record.BorrowerPhone}");
			sb.AppendLine($"   🏠 {item.Record.BorrowerAddress}");
			sb.AppendLine($"   🗓 Due: {item.Record.DueDate}");
			sb.AppendLine($"   ⏰ Overdue: {item.Record.OverdueDays} day(s)");
			sb.AppendLine($"   💰 Fine: Rs. {item.Record.FineAmount}");
			sb.AppendLine();
		}

		if (overdue.Count == 0)
			sb.AppendLine("✅ No overdue books! All borrowers are on time.");

		var page = new DashboardDetailPage("💰 Fine Details", sb.ToString(), Color.FromArgb("#DC2626"));
		await Navigation.PushModalAsync(page);
	}

	// ── EXPORT TO EXCEL (CSV) ────────────────────────
	private async void OnExportExcelClicked(object sender, EventArgs e)
	{
		try
		{
			var sb = new StringBuilder();

			// ── Sheet 1: Books ──
			sb.AppendLine("=== BOOKS ===");
			sb.AppendLine("Title,Author,ISBN,Category,Added Date,Available Copies,Total Borrowed");
			foreach (var b in allBooks)
				sb.AppendLine($"\"{b.Title}\",\"{b.Author}\",\"{b.ISBN}\",\"{b.Category}\",\"{b.AddedDate}\",{b.Copies},{b.BorrowedCount}");

			sb.AppendLine();

			// ── Sheet 2: Active Borrows ──
			sb.AppendLine("=== ACTIVE BORROWS ===");
			sb.AppendLine("Book Title,Borrower Name,Phone,Address,Borrow Date,Due Date,Days Allowed,Days Left,Overdue Days,Fine (Rs.)");
			foreach (var book in allBooks)
			{
				foreach (var r in book.Borrows.Where(r => string.IsNullOrEmpty(r.ReturnedDate)))
				{
					sb.AppendLine($"\"{book.Title}\",\"{r.BorrowerName}\",\"{r.BorrowerPhone}\"," +
								  $"\"{r.BorrowerAddress}\",\"{r.BorrowDate}\",\"{r.DueDate}\"," +
								  $"{r.AllowedDays},{r.DaysLeft},{r.OverdueDays},{r.FineAmount}");
				}
			}

			sb.AppendLine();

			// ── Sheet 3: Full Borrow History ──
			sb.AppendLine("=== FULL BORROW HISTORY ===");
			sb.AppendLine("Book Title,Borrower Name,Phone,Address,Borrow Date,Due Date,Days Allowed,Returned Date,Fine (Rs.)");
			foreach (var book in allBooks)
			{
				foreach (var r in book.Borrows)
				{
					string returned = string.IsNullOrEmpty(r.ReturnedDate) ? "Not Returned" : r.ReturnedDate;
					int fine = string.IsNullOrEmpty(r.ReturnedDate) ? r.FineAmount : 0;
					sb.AppendLine($"\"{book.Title}\",\"{r.BorrowerName}\",\"{r.BorrowerPhone}\"," +
								  $"\"{r.BorrowerAddress}\",\"{r.BorrowDate}\",\"{r.DueDate}\"," +
								  $"{r.AllowedDays},\"{returned}\",{fine}");
				}
			}

			// Save file
			string fileName = $"LibraryReport_{DateTime.Now:yyyyMMdd_HHmm}.csv";
			string filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);
			File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

			// Share file so user can open/save in Excel
			await Share.Default.RequestAsync(new ShareFileRequest
			{
				Title = "Library Report",
				File = new ShareFile(filePath)
			});
		}
		catch (Exception ex)
		{
			await DisplayAlert("Export Error", ex.Message, "OK");
		}
	}

	// ── ADD BOOK ────────────────────────────────────
	private async void OnAddBookClicked(object sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(titleEntry.Text) || string.IsNullOrWhiteSpace(authorEntry.Text))
		{
			await DisplayAlert("Error", "Title and Author are required.", "OK");
			return;
		}
		var book = new Book
		{
			Title = titleEntry.Text.Trim(),
			Author = authorEntry.Text.Trim(),
			Category = categoryPicker.SelectedItem?.ToString() ?? "General",
			ISBN = isbnEntry.Text?.Trim() ?? "",
			Copies = int.TryParse(copiesEntry.Text, out int c) ? c : 1,
			AddedDate = DateTime.Today.ToString("dd MMM yyyy")
		};
		book.StatusText = $"{book.Copies} Available";
		book.StatusColor = "#22c55e";
		allBooks.Add(book); books.Add(book);
		UpdateStats(); SaveData(); ClearForm();
	}

	// ── DELETE BOOK ─────────────────────────────────
	private async void OnDeleteClicked(object sender, EventArgs e)
	{
		var book = (Book)((Button)sender).BindingContext;
		if (!await DisplayAlert("Delete", $"Delete '{book.Title}'?", "Yes", "No")) return;
		allBooks.Remove(book); books.Remove(book);
		UpdateStats(); SaveData();
	}

	// ── BORROW BOOK ─────────────────────────────────
	private async void OnBorrowClicked(object sender, EventArgs e)
	{
		var book = (Book)((Button)sender).BindingContext;
		if (book.Copies <= 0) { await DisplayAlert("Sorry", "No copies available!", "OK"); return; }

		var form = new BorrowFormPage(book.Title);
		await Navigation.PushModalAsync(form);
		while (Navigation.ModalStack.Contains(form)) await Task.Delay(100);
		if (!form.Confirmed) return;

		var dueDate = DateTime.Today.AddDays(form.AllowedDays);
		book.Borrows.Add(new BorrowRecord
		{
			BorrowerName = form.BorrowerName,
			BorrowerPhone = form.BorrowerPhone,
			BorrowerAddress = form.BorrowerAddress,
			BorrowDate = DateTime.Now.ToString("dd MMM yyyy"),
			DueDate = dueDate.ToString("yyyy-MM-dd"),
			AllowedDays = form.AllowedDays,
			ReturnedDate = ""
		});
		book.Copies--; book.BorrowedCount++;
		book.StatusText = book.Copies > 0 ? $"{book.Copies} Available" : "Not Available";
		book.StatusColor = book.Copies > 0 ? "#22c55e" : "#ef4444";
		RefreshBorrowerSummary(book); RefreshBookInList(book); UpdateStats(); SaveData();
		await DisplayAlert("✅ Borrowed!", $"Book: {book.Title}\nBorrower: {form.BorrowerName}\nDue Date: {dueDate:dd MMM yyyy}\nFine if late: Rs. 500/day", "OK");
	}

	// ── RETURN BOOK ─────────────────────────────────
	private async void OnReturnClicked(object sender, EventArgs e)
	{
		var book = (Book)((Button)sender).BindingContext;
		var active = book.Borrows.Where(b => string.IsNullOrEmpty(b.ReturnedDate)).ToList();
		if (active.Count == 0) { await DisplayAlert("Error", "No borrowed copies to return!", "OK"); return; }

		BorrowRecord selected;
		if (active.Count == 1) { selected = active[0]; }
		else
		{
			var names = active.Select(b => $"{b.BorrowerName} (due {b.DueDate})").ToArray();
			string pick = await DisplayActionSheet("Who is returning?", "Cancel", null, names);
			if (pick == null || pick == "Cancel") return;
			selected = active[Array.IndexOf(names, pick)];
		}

		string fineMsg = selected.FineAmount > 0
			? $"\n⚠️ Overdue by {selected.OverdueDays} day(s)\n💰 Fine: Rs. {selected.FineAmount}"
			: "\n✅ Returned on time!";

		if (!await DisplayAlert("Return Book", $"Borrower: {selected.BorrowerName}\nDue: {selected.DueDate}{fineMsg}\n\nConfirm return?", "Yes", "No")) return;

		selected.ReturnedDate = DateTime.Now.ToString("dd MMM yyyy HH:mm");
		book.Copies++; book.BorrowedCount = Math.Max(0, book.BorrowedCount - 1);
		book.StatusText = $"{book.Copies} Available";
		book.StatusColor = "#22c55e";
		RefreshBorrowerSummary(book); RefreshBookInList(book); UpdateStats(); SaveData();
		await DisplayAlert("Returned!", $"'{book.Title}' returned.\n{(selected.FineAmount > 0 ? $"Fine collected: Rs. {selected.FineAmount}" : "No fine!")}", "OK");
	}

	// ── VIEW HISTORY ────────────────────────────────
	private async void OnViewHistoryClicked(object sender, EventArgs e)
	{
		var book = (Book)((Button)sender).BindingContext;
		if (book.Borrows.Count == 0) { await DisplayAlert("History", "No borrow history.", "OK"); return; }

		var sb = new StringBuilder();
		foreach (var b in book.Borrows.AsEnumerable().Reverse())
		{
			string status = string.IsNullOrEmpty(b.ReturnedDate)
				? $"⏳ Not returned | Days left: {b.DaysLeft} | Fine: Rs. {b.FineAmount}"
				: $"✅ Returned: {b.ReturnedDate}";
			sb.AppendLine($"👤 {b.BorrowerName}");
			sb.AppendLine($"   📞 {b.BorrowerPhone}");
			sb.AppendLine($"   🏠 {b.BorrowerAddress}");
			sb.AppendLine($"   📅 Borrowed: {b.BorrowDate}");
			sb.AppendLine($"   🗓 Due: {b.DueDate}  ({b.AllowedDays} days)");
			sb.AppendLine($"   {status}");
			sb.AppendLine();
		}
		await DisplayAlert($"History — {book.Title}", sb.ToString(), "Close");
	}

	// ── SEARCH ──────────────────────────────────────
	private void OnSearchChanged(object sender, TextChangedEventArgs e)
	{
		var q = e.NewTextValue?.ToLower() ?? "";
		books.Clear();
		var f = string.IsNullOrWhiteSpace(q) ? (IEnumerable<Book>)allBooks
			: allBooks.Where(b => b.Title.ToLower().Contains(q) || b.Author.ToLower().Contains(q)
							   || b.Category.ToLower().Contains(q) || b.ISBN.ToLower().Contains(q));
		foreach (var b in f) books.Add(b);
	}

	private void OnClearSearchClicked(object sender, EventArgs e)
	{
		searchEntry.Text = "";
		books.Clear();
		foreach (var b in allBooks) books.Add(b);
	}

	// ── HELPERS ─────────────────────────────────────
	void RefreshBorrowerSummary(Book book)
	{
		var active = book.Borrows.Where(b => string.IsNullOrEmpty(b.ReturnedDate)).ToList();
		if (active.Count == 0) { book.HasActiveBorrowers = false; book.ActiveBorrowersSummary = ""; return; }
		book.HasActiveBorrowers = true;
		book.ActiveBorrowersSummary = string.Join("\n", active.Select(b =>
		{
			string fi = b.FineAmount > 0 ? $" | ⚠️ Fine: Rs. {b.FineAmount} ({b.OverdueDays}d late)" : $" | ✅ {b.DaysLeft} day(s) left";
			return $"• {b.BorrowerName}  📞 {b.BorrowerPhone}\n  🏠 {b.BorrowerAddress}\n  Due: {b.DueDate}{fi}";
		}));
	}

	void RefreshBookInList(Book book)
	{
		var i = books.IndexOf(book); if (i >= 0) { books.RemoveAt(i); books.Insert(i, book); }
		var j = allBooks.IndexOf(book); if (j >= 0) { allBooks.RemoveAt(j); allBooks.Insert(j, book); }
	}

	void UpdateStats()
	{
		totalTitlesLabel.Text = allBooks.Count.ToString();
		totalCopiesLabel.Text = allBooks.Sum(b => b.Copies + b.BorrowedCount).ToString();
		availableLabel.Text = allBooks.Count(b => b.Copies > 0).ToString();
		borrowedLabel.Text = allBooks.Sum(b => b.BorrowedCount).ToString();
		unavailableLabel.Text = allBooks.Count(b => b.Copies == 0).ToString();

		var activeBorrows = allBooks.SelectMany(b => b.Borrows).Where(b => string.IsNullOrEmpty(b.ReturnedDate)).ToList();
		overdueCountLabel.Text = activeBorrows.Count(b => b.OverdueDays > 0).ToString();
		totalFineLabel.Text = $"Rs. {activeBorrows.Sum(b => b.FineAmount)}";
	}

	void ClearForm()
	{
		titleEntry.Text = ""; authorEntry.Text = ""; isbnEntry.Text = ""; copiesEntry.Text = "";
		categoryPicker.SelectedIndex = -1;
	}
}