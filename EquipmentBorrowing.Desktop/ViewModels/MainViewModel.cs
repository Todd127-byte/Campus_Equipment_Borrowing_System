using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentBorrowing.Application.Models;
using EquipmentBorrowing.Contracts;
using EquipmentBorrowing.Desktop.Services;
using EquipmentBorrowing.Desktop.ViewModels;
using EquipmentBorrowing.Domain;
using System.Collections.ObjectModel;
using System.Globalization;

namespace EquipmentBorrowing.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly EquipmentBorrowingApiClient _api;

    public ObservableCollection<Student> Students { get; } = [];
    public ObservableCollection<Equipment> EquipmentCatalog { get; } = [];
    public ObservableCollection<EquipmentSelectionOption> AvailableEquipment { get; } = [];
    public ObservableCollection<ActiveBorrowingSummary> ActiveBorrowings { get; } = [];
    public ObservableCollection<BorrowingRecordSummary> SearchResults { get; } = [];
    public ObservableCollection<BorrowingRecordSummary> StudentHistory { get; } = [];
    public ObservableCollection<BorrowingRecordSummary> EquipmentHistory { get; } = [];
    public string[] StatusFilterOptions { get; } = ["All", "Active", "Returned"];
    public string[] SortFieldOptions { get; } = ["Checkout date", "Expected return date"];

    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string statusMessage = "Starting API connection…";
    [ObservableProperty] private bool hasNoEquipment;
    [ObservableProperty] private bool hasNoStudents;
    [ObservableProperty] private bool hasNoActiveBorrowings;
    [ObservableProperty] private bool hasNoSearchResults;
    [ObservableProperty] private bool hasNoStudentHistory;
    [ObservableProperty] private bool hasNoEquipmentHistory;

    [ObservableProperty] private Student? selectedStudent;
    [ObservableProperty] private Student? selectedBorrowStudent;
    [ObservableProperty] private Student? selectedHistoryStudent;
    [ObservableProperty] private Equipment? selectedEquipment;
    [ObservableProperty] private Equipment? selectedHistoryEquipment;
    [ObservableProperty] private ActiveBorrowingSummary? selectedBorrowing;

    [ObservableProperty] private string newStudentNumber = string.Empty;
    [ObservableProperty] private string newStudentName = string.Empty;
    [ObservableProperty] private string newStudentContact = string.Empty;
    [ObservableProperty] private string editStudentNumber = string.Empty;
    [ObservableProperty] private string editStudentName = string.Empty;
    [ObservableProperty] private string editStudentContact = string.Empty;

    [ObservableProperty] private string newEquipmentIdentifier = string.Empty;
    [ObservableProperty] private string newEquipmentName = string.Empty;
    [ObservableProperty] private string newEquipmentDescription = string.Empty;
    [ObservableProperty] private string editEquipmentIdentifier = string.Empty;
    [ObservableProperty] private string editEquipmentName = string.Empty;
    [ObservableProperty] private string editEquipmentDescription = string.Empty;

    [ObservableProperty] private DateTimeOffset? expectedReturnDate = DateTimeOffset.Now.Date.AddDays(7);
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedStatusFilter = "All";
    [ObservableProperty] private string selectedSortField = "Checkout date";
    [ObservableProperty] private bool sortDescending;

    public string EligibilityActionLabel => SelectedStudent?.IsAllowedToBorrow == true
        ? "Restrict borrowing"
        : "Allow borrowing";

    public MainViewModel(EquipmentBorrowingApiClient api) => _api = api;

    public Task InitializeAsync() => RefreshAsync();

    [RelayCommand]
    private Task RetryAsync() => RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Connecting to the API…";
        try
        {
            await LoadCollectionsAsync();
            await SearchBorrowingsCoreAsync();
            StatusMessage = "Records refreshed from the API.";
        }
        catch (Exception exception)
        {
            await HandleApiFailureAsync(exception, refreshAfterMissing: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RegisterStudentAsync()
    {
        await RunAsync(async () =>
        {
            await _api.CreateStudentAsync(new CreateStudentRequest(NewStudentNumber, NewStudentName, NewStudentContact));
            NewStudentNumber = NewStudentName = NewStudentContact = string.Empty;
        }, "Student registered.");
    }

    [RelayCommand]
    private async Task UpdateStudentAsync()
    {
        if (SelectedStudent is null)
        {
            StatusMessage = "Select a student to edit.";
            return;
        }

        var id = ToApiId(SelectedStudent.Id);
        await RunAsync(
            () => _api.UpdateStudentAsync(id, new UpdateStudentRequest(EditStudentNumber, EditStudentName, EditStudentContact)),
            "Student information updated.");
    }

    [RelayCommand]
    private async Task ToggleEligibilityAsync()
    {
        if (SelectedStudent is null)
        {
            StatusMessage = "Select a student to change borrowing eligibility.";
            return;
        }

        var id = ToApiId(SelectedStudent.Id);
        var isEligible = !SelectedStudent.IsAllowedToBorrow;
        await RunAsync(
            () => _api.SetEligibilityAsync(id, isEligible),
            isEligible ? "Student can borrow equipment." : "Student is restricted from new checkouts.");
    }

    [RelayCommand]
    private async Task RegisterEquipmentAsync()
    {
        await RunAsync(async () =>
        {
            await _api.CreateEquipmentAsync(new CreateEquipmentRequest(
                NewEquipmentIdentifier,
                NewEquipmentName,
                NewEquipmentDescription));
            NewEquipmentIdentifier = NewEquipmentName = NewEquipmentDescription = string.Empty;
        }, "Equipment registered and marked available.");
    }

    [RelayCommand]
    private async Task UpdateEquipmentAsync()
    {
        if (SelectedEquipment is null)
        {
            StatusMessage = "Select equipment to edit.";
            return;
        }

        var id = ToApiId(SelectedEquipment.Id);
        await RunAsync(
            () => _api.UpdateEquipmentAsync(
                id,
                new UpdateEquipmentRequest(EditEquipmentIdentifier, EditEquipmentName, EditEquipmentDescription)),
            "Equipment information updated.");
    }

    [RelayCommand]
    private async Task BorrowSingleAsync()
    {
        var selected = AvailableEquipment.Where(option => option.IsSelected).Select(option => option.Equipment.Id).ToArray();
        if (SelectedBorrowStudent is null || selected.Length != 1 || ExpectedReturnDate is null)
        {
            StatusMessage = "Choose one eligible student, exactly one available item, and an expected return date.";
            return;
        }

        var studentId = ToApiId(SelectedBorrowStudent.Id);
        var equipmentId = ToApiId(selected[0]);
        var dueDate = FormatDate(ExpectedReturnDate.Value.Date);
        await RunAsync(
            () => _api.CreateBorrowingAsync(new CreateBorrowingRequest(studentId, equipmentId, dueDate)),
            "Equipment borrowed successfully.");
    }

    [RelayCommand]
    private async Task BorrowMultipleAsync()
    {
        var selected = AvailableEquipment.Where(option => option.IsSelected)
            .Select(option => option.Equipment.Id)
            .Distinct()
            .ToArray();
        if (SelectedBorrowStudent is null || selected.Length < 2 || ExpectedReturnDate is null)
        {
            StatusMessage = "Choose one eligible student, at least two distinct available items, and an expected return date.";
            return;
        }

        var studentId = ToApiId(SelectedBorrowStudent.Id);
        var equipmentIds = selected.Select(ToApiId).ToArray();
        var dueDate = FormatDate(ExpectedReturnDate.Value.Date);
        await RunAsync(
            () => _api.CreateCheckoutAsync(new CreateCheckoutRequest(studentId, equipmentIds, dueDate)),
            $"Checked out {selected.Length} items in one transaction.");
    }

    [RelayCommand]
    private async Task ReturnSelectedAsync()
    {
        if (SelectedBorrowing is null)
        {
            StatusMessage = "Select an active borrowing to return.";
            return;
        }

        var borrowingId = SelectedBorrowing.BorrowingId.ToString("D", CultureInfo.InvariantCulture);
        await RunAsync(() => _api.ReturnBorrowingAsync(borrowingId), "Equipment returned successfully.");
    }

    [RelayCommand]
    private async Task LoadStudentHistoryAsync()
    {
        if (SelectedHistoryStudent is null)
        {
            StatusMessage = "Select a student to view borrowing history.";
            return;
        }

        var id = ToApiId(SelectedHistoryStudent.Id);
        await RunAsync(async () =>
        {
            var records = await _api.GetStudentBorrowingsAsync(id);
            Replace(StudentHistory, records.Select(ToBorrowingRecord));
            HasNoStudentHistory = StudentHistory.Count == 0;
        }, "Student borrowing history loaded.", refresh: false);
    }

    [RelayCommand]
    private async Task LoadEquipmentHistoryAsync()
    {
        if (SelectedHistoryEquipment is null)
        {
            StatusMessage = "Select equipment to view borrowing history.";
            return;
        }

        var id = ToApiId(SelectedHistoryEquipment.Id);
        await RunAsync(async () =>
        {
            var records = await _api.GetEquipmentBorrowingsAsync(id);
            Replace(EquipmentHistory, records.Select(ToBorrowingRecord));
            HasNoEquipmentHistory = EquipmentHistory.Count == 0;
        }, "Equipment borrowing history loaded.", refresh: false);
    }

    [RelayCommand]
    private Task SearchBorrowingsAsync() =>
        RunAsync(SearchBorrowingsCoreAsync, "Borrowing search completed.", refresh: false);

    [RelayCommand]
    private async Task ResetSearchAsync()
    {
        SearchText = string.Empty;
        SelectedStatusFilter = "All";
        SelectedSortField = "Checkout date";
        SortDescending = false;
        await SearchBorrowingsAsync();
    }

    private async Task SearchBorrowingsCoreAsync()
    {
        var status = StatusFilterOptions.Contains(SelectedStatusFilter, StringComparer.OrdinalIgnoreCase)
            ? SelectedStatusFilter
            : "All";
        var sort = SelectedSortField == "Expected return date" ? "expectedReturnDate" : "borrowedDate";
        var direction = SortDescending ? "desc" : "asc";
        var records = await _api.GetBorrowingsAsync(SearchText, status, sort, direction);
        Replace(SearchResults, records.Select(ToBorrowingRecord));
        HasNoSearchResults = SearchResults.Count == 0;
    }

    private async Task RunAsync(Func<Task> action, string successMessage, bool refresh = true)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Sending request to the API…";
        try
        {
            await action();
            if (refresh)
            {
                await LoadCollectionsAsync();
                await SearchBorrowingsCoreAsync();
                await RefreshSelectedHistoriesAsync();
            }

            StatusMessage = successMessage;
        }
        catch (Exception exception)
        {
            await HandleApiFailureAsync(exception, refreshAfterMissing: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadCollectionsAsync()
    {
        var previousStudentId = SelectedStudent?.Id;
        var previousBorrowStudentId = SelectedBorrowStudent?.Id;
        var previousHistoryStudentId = SelectedHistoryStudent?.Id;
        var previousEquipmentId = SelectedEquipment?.Id;
        var previousHistoryEquipmentId = SelectedHistoryEquipment?.Id;

        var studentsTask = _api.GetStudentsAsync();
        var equipmentTask = _api.GetEquipmentAsync();
        var availableTask = _api.GetEquipmentAsync(available: true);
        var activeTask = _api.GetBorrowingsAsync(status: "Active", sort: "borrowedDate", direction: "asc");
        await Task.WhenAll(studentsTask, equipmentTask, availableTask, activeTask);

        var students = (await studentsTask).Select(ToStudent).ToArray();
        var equipment = (await equipmentTask).Select(ToEquipment).ToArray();
        var available = (await availableTask).Select(ToEquipment).ToArray();
        var active = (await activeTask).Select(ToActiveBorrowing).ToArray();

        Replace(Students, students);
        Replace(EquipmentCatalog, equipment);
        Replace(AvailableEquipment, available.Select(item => new EquipmentSelectionOption(item)));
        Replace(ActiveBorrowings, active);

        SelectedStudent = FindStudent(previousStudentId);
        SelectedBorrowStudent = FindStudent(previousBorrowStudentId);
        SelectedHistoryStudent = FindStudent(previousHistoryStudentId);
        SelectedEquipment = FindEquipment(previousEquipmentId);
        SelectedHistoryEquipment = FindEquipment(previousHistoryEquipmentId);
        if (SelectedBorrowing is not null && !ActiveBorrowings.Any(item => item.BorrowingId == SelectedBorrowing.BorrowingId))
        {
            SelectedBorrowing = null;
        }

        HasNoStudents = Students.Count == 0;
        HasNoEquipment = EquipmentCatalog.Count == 0;
        HasNoActiveBorrowings = ActiveBorrowings.Count == 0;
    }

    private async Task RefreshSelectedHistoriesAsync()
    {
        if (SelectedHistoryStudent is not null)
        {
            var rows = await _api.GetStudentBorrowingsAsync(ToApiId(SelectedHistoryStudent.Id));
            Replace(StudentHistory, rows.Select(ToBorrowingRecord));
            HasNoStudentHistory = StudentHistory.Count == 0;
        }

        if (SelectedHistoryEquipment is not null)
        {
            var rows = await _api.GetEquipmentBorrowingsAsync(ToApiId(SelectedHistoryEquipment.Id));
            Replace(EquipmentHistory, rows.Select(ToBorrowingRecord));
            HasNoEquipmentHistory = EquipmentHistory.Count == 0;
        }
    }

    private async Task HandleApiFailureAsync(Exception exception, bool refreshAfterMissing)
    {
        if (exception is ApiOutcomeUnknownException)
        {
            try
            {
                await LoadCollectionsAsync();
                await SearchBorrowingsCoreAsync();
                await RefreshSelectedHistoriesAsync();
            }
            catch
            {
                // Preserve the unknown-outcome message if a fresh read is not available.
            }
        }
        else if (refreshAfterMissing && exception is ApiResponseException { StatusCode: 404 })
        {
            try
            {
                await LoadCollectionsAsync();
            }
            catch
            {
                // Keep the original not-found response visible.
            }
        }

        StatusMessage = exception switch
        {
            ApiConnectionException => exception.Message,
            ApiOutcomeUnknownException => exception.Message,
            ApiResponseException { StatusCode: >= 500 } response => $"The API returned HTTP {response.StatusCode}: {response.Message}",
            ApiResponseException response => response.Message,
            _ => "The desktop could not complete the API request. Refresh the data and try again."
        };
    }

    private static Student ToStudent(StudentDto dto) => new(
        ParseDatabaseId(dto.Id),
        dto.StudentNumber,
        dto.FullName,
        dto.Contact,
        dto.IsEligible);

    private static Equipment ToEquipment(EquipmentDto dto) => new(
        ParseDatabaseId(dto.Id),
        dto.EquipmentCode,
        dto.Name,
        dto.Description,
        dto.IsAvailable);

    private static ActiveBorrowingSummary ToActiveBorrowing(BorrowingDto dto) => new(
        Guid.Parse(dto.Id),
        ParseDatabaseId(dto.StudentId),
        dto.StudentName,
        ParseDatabaseId(dto.EquipmentId),
        dto.EquipmentName,
        ToDateTime(dto.ExpectedReturnDate),
        ParseStatus(dto.Status),
        ToDateTime(dto.BorrowedDate),
        dto.ReturnedDate.HasValue ? ToDateTime(dto.ReturnedDate.Value) : null,
        dto.StudentNumber,
        dto.EquipmentCode);

    private static BorrowingRecordSummary ToBorrowingRecord(BorrowingDto dto) => new(
        Guid.Parse(dto.Id),
        ParseDatabaseId(dto.StudentId),
        dto.StudentNumber,
        dto.StudentName,
        ParseDatabaseId(dto.EquipmentId),
        dto.EquipmentCode,
        dto.EquipmentName,
        ToDateTime(dto.BorrowedDate),
        ToDateTime(dto.ExpectedReturnDate),
        dto.ReturnedDate.HasValue ? ToDateTime(dto.ReturnedDate.Value) : null,
        ParseStatus(dto.Status));

    private static DateTime ToDateTime(DateOnly date) =>
        DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

    private static BorrowingStatus ParseStatus(string value) =>
        Enum.Parse<BorrowingStatus>(value, ignoreCase: true);

    private static int ParseDatabaseId(string id) =>
        int.Parse(id, NumberStyles.None, CultureInfo.InvariantCulture);

    private static string ToApiId(int id) => id.ToString(CultureInfo.InvariantCulture);

    private static string FormatDate(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private Student? FindStudent(int? id) => id.HasValue ? Students.FirstOrDefault(item => item.Id == id.Value) : null;

    private Equipment? FindEquipment(int? id) => id.HasValue ? EquipmentCatalog.FirstOrDefault(item => item.Id == id.Value) : null;

    private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> records)
    {
        collection.Clear();
        foreach (var record in records)
        {
            collection.Add(record);
        }
    }

    partial void OnSelectedStudentChanged(Student? value)
    {
        EditStudentNumber = value?.InstitutionalStudentNumber ?? string.Empty;
        EditStudentName = value?.Name ?? string.Empty;
        EditStudentContact = value?.ContactInformation ?? string.Empty;
        OnPropertyChanged(nameof(EligibilityActionLabel));
    }

    partial void OnSelectedEquipmentChanged(Equipment? value)
    {
        EditEquipmentIdentifier = value?.EquipmentIdentifier ?? string.Empty;
        EditEquipmentName = value?.Name ?? string.Empty;
        EditEquipmentDescription = value?.Description ?? string.Empty;
    }
}
