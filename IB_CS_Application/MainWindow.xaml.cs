using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace HouseManagementApp
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient _client = new();
        private const string ApiBase = "http://localhost:5000/api";

        private readonly ObservableCollection<TaskItem> _tasks = [];
        private readonly ObservableCollection<ExpenseItem> _expenses = [];
        private readonly ObservableCollection<InventoryItem> _inventory = [];
        private readonly ObservableCollection<NoteItem> _notes = [];

        public MainWindow()
        {
            InitializeComponent();
            SetupUI();
            _ = LoadAllData();
        }

        private void SetupUI()
        {
            TasksListView.ItemsSource = _tasks;
            ExpensesListView.ItemsSource = _expenses;
            InventoryListView.ItemsSource = _inventory;
            NotesListBox.ItemsSource = _notes;

            PriorityComboBox.ItemsSource = new[] { "High", "Medium", "Low" };
            PriorityComboBox.SelectedIndex = 1;

            ExpenseCategoryComboBox.ItemsSource = new[] { "Groceries", "Utilities", "Maintenance", "Other" };
            ExpenseCategoryComboBox.SelectedIndex = 3;

            ShowTab("Tasks");
        }

        private async Task LoadAllData()
        {
            try
            {
                await LoadTasks();
                await LoadExpenses();
                await LoadInventory();
                await LoadNotes();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error connecting to backend: {ex.Message}\n\nMake sure Python backend is running!",
                    "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Task Methods
        private async Task LoadTasks()
        {
            var response = await _client.GetAsync($"{ApiBase}/tasks");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var taskList = JsonSerializer.Deserialize<TaskItem[]>(json);
                _tasks.Clear();
                if (taskList != null)
                {
                    foreach (var task in taskList)
                        _tasks.Add(task);
                }
            }
        }

        private async void AddTask_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TaskTextBox.Text)) return;

            var task = new { task = TaskTextBox.Text, priority = PriorityComboBox.SelectedItem?.ToString() ?? "Medium" };
            var json = JsonSerializer.Serialize(task);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.PostAsync($"{ApiBase}/tasks", content);
            if (response.IsSuccessStatusCode)
            {
                TaskTextBox.Clear();
                await LoadTasks();
            }
        }

        private async void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (TasksListView.SelectedItem is TaskItem task)
            {
                var index = _tasks.IndexOf(task);
                var update = new { status = "Completed" };
                var json = JsonSerializer.Serialize(update);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                await _client.PutAsync($"{ApiBase}/tasks/{index}", content);
                await LoadTasks();
            }
        }

        private async void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (TasksListView.SelectedItem is TaskItem task)
            {
                var index = _tasks.IndexOf(task);
                await _client.DeleteAsync($"{ApiBase}/tasks/{index}");
                await LoadTasks();
            }
        }

        // Expense Methods
        private async Task LoadExpenses()
        {
            var response = await _client.GetAsync($"{ApiBase}/expenses");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var expenseList = JsonSerializer.Deserialize<ExpenseItem[]>(json);
                _expenses.Clear();
                if (expenseList != null)
                {
                    foreach (var expense in expenseList)
                        _expenses.Add(expense);
                }
                await UpdateExpenseTotal();
            }
        }

        private async void AddExpense_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ExpenseDescTextBox.Text) ||
                string.IsNullOrWhiteSpace(ExpenseAmountTextBox.Text)) return;

            if (!decimal.TryParse(ExpenseAmountTextBox.Text, out decimal amount))
            {
                MessageBox.Show("Please enter a valid amount!", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var expense = new
            {
                description = ExpenseDescTextBox.Text,
                amount,
                category = ExpenseCategoryComboBox.SelectedItem?.ToString() ?? "Other"
            };
            var json = JsonSerializer.Serialize(expense);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.PostAsync($"{ApiBase}/expenses", content);
            if (response.IsSuccessStatusCode)
            {
                ExpenseDescTextBox.Clear();
                ExpenseAmountTextBox.Clear();
                await LoadExpenses();
            }
        }

        private async void DeleteExpense_Click(object sender, RoutedEventArgs e)
        {
            if (ExpensesListView.SelectedItem is ExpenseItem expense)
            {
                var index = _expenses.IndexOf(expense);
                await _client.DeleteAsync($"{ApiBase}/expenses/{index}");
                await LoadExpenses();
            }
        }

        private async Task UpdateExpenseTotal()
        {
            var response = await _client.GetAsync($"{ApiBase}/expenses/total");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("total", out var totalElem) &&
                    totalElem.TryGetDecimal(out decimal total))
                {
                    ExpenseTotalText.Text = $"Total: ${total:F2}";
                }
                else
                {
                    ExpenseTotalText.Text = "Total: $0.00";
                }
            }
        }

        // Inventory Methods
        private async Task LoadInventory()
        {
            var response = await _client.GetAsync($"{ApiBase}/inventory");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var inventoryList = JsonSerializer.Deserialize<InventoryItem[]>(json);
                _inventory.Clear();
                if (inventoryList != null)
                {
                    foreach (var item in inventoryList)
                        _inventory.Add(item);
                }
            }
        }

        private async void AddInventory_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(InventoryItemTextBox.Text) ||
                string.IsNullOrWhiteSpace(InventoryQtyTextBox.Text)) return;

            var item = new
            {
                item = InventoryItemTextBox.Text,
                quantity = InventoryQtyTextBox.Text,
                location = InventoryLocationTextBox.Text ?? ""
            };
            var json = JsonSerializer.Serialize(item);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.PostAsync($"{ApiBase}/inventory", content);
            if (response.IsSuccessStatusCode)
            {
                InventoryItemTextBox.Clear();
                InventoryQtyTextBox.Clear();
                InventoryLocationTextBox.Clear();
                await LoadInventory();
            }
        }

        private async void DeleteInventory_Click(object sender, RoutedEventArgs e)
        {
            if (InventoryListView.SelectedItem is InventoryItem item)
            {
                var index = _inventory.IndexOf(item);
                await _client.DeleteAsync($"{ApiBase}/inventory/{index}");
                await LoadInventory();
            }
        }

        // Note Methods
        private async Task LoadNotes()
        {
            var response = await _client.GetAsync($"{ApiBase}/notes");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var noteList = JsonSerializer.Deserialize<NoteItem[]>(json);
                _notes.Clear();
                if (noteList != null)
                {
                    foreach (var note in noteList)
                        _notes.Add(note);
                }
            }
        }

        private async void AddNote_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NoteTitleTextBox.Text) ||
                string.IsNullOrWhiteSpace(NoteContentTextBox.Text)) return;

            var note = new { title = NoteTitleTextBox.Text, content = NoteContentTextBox.Text };
            var json = JsonSerializer.Serialize(note);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _client.PostAsync($"{ApiBase}/notes", content);
            if (response.IsSuccessStatusCode)
            {
                NoteTitleTextBox.Clear();
                NoteContentTextBox.Clear();
                await LoadNotes();
            }
        }

        private void NotesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NotesListBox.SelectedItem is NoteItem note)
            {
                NoteContentTextBox.Text = note.Content;
            }
            else
            {
                NoteContentTextBox.Clear();
            }
        }

        private async void DeleteNote_Click(object sender, RoutedEventArgs e)
        {
            if (NotesListBox.SelectedItem is NoteItem note)
            {
                var index = _notes.IndexOf(note);
                await _client.DeleteAsync($"{ApiBase}/notes/{index}");
                NoteContentTextBox.Clear();
                await LoadNotes();
            }
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string tabName)
            {
                ShowTab(tabName);
            }
        }

        private void ShowTab(string tabName)
        {
            TasksTab.Visibility = tabName == "Tasks" ? Visibility.Visible : Visibility.Collapsed;
            ExpensesTab.Visibility = tabName == "Expenses" ? Visibility.Visible : Visibility.Collapsed;
            InventoryTab.Visibility = tabName == "Inventory" ? Visibility.Visible : Visibility.Collapsed;
            NotesTab.Visibility = tabName == "Notes" ? Visibility.Visible : Visibility.Collapsed;

            TasksButton.Style = tabName == "Tasks" ? (Style)FindResource("ActiveNavButton") : (Style)FindResource("NavButton");
            ExpensesButton.Style = tabName == "Expenses" ? (Style)FindResource("ActiveNavButton") : (Style)FindResource("NavButton");
            InventoryButton.Style = tabName == "Inventory" ? (Style)FindResource("ActiveNavButton") : (Style)FindResource("NavButton");
            NotesButton.Style = tabName == "Notes" ? (Style)FindResource("ActiveNavButton") : (Style)FindResource("NavButton");
        }
    }

    // Data Models - Fixed with required properties and proper naming
    public class TaskItem
    {
        public required string Task { get; set; }
        public required string Priority { get; set; }
        public required string Date { get; set; }
        public required string Status { get; set; }
    }

    public class ExpenseItem
    {
        public required string Description { get; set; }
        public decimal Amount { get; set; }
        public required string Category { get; set; }
        public required string Date { get; set; }
    }

    public class InventoryItem
    {
        public required string Item { get; set; }
        public required string Quantity { get; set; }
        public required string Location { get; set; }
        public required string Date { get; set; }
    }

    public class NoteItem
    {
        public required string Title { get; set; }
        public required string Content { get; set; }
        public required string Date { get; set; }
        public string DisplayText => $"{Title} - {Date}";
    }
}