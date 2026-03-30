using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace CalendarTodo;

public class TodoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public DateTime StartDate { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedDate { get; set; }
}

public partial class Form1 : Form
{
    private List<TodoItem> _todos = new();
    private DateTime _currentMonth;
    private DateTime _selectedDate = DateTime.Today;
    private Panel _calendarPanel;
    private Panel _todoPanel;
    private Panel _progressHeaderPanel;
    private Panel _progressContentPanel;
    private Label _monthLabel;
    private Button _prevMonthBtn;
    private Button _nextMonthBtn;
    private Label _selectedDateLabel;
    private TextBox _newTodoTextBox;
    private Button _addTodoBtn;
    private FlowLayoutPanel _todoListPanel;
    private Panel[] _calendarCells = new Panel[42];
    private Label[] _dayHeaders = new Label[7];
    private List<DateTime> _timelineDates = new();
    
    private float _baseWidth = 1400;
    private float _baseHeight = 900;
    private float _scaleFactor = 1f;
    
    private const string DataFile = "todos.json";

    public Form1()
    {
        _currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        
        Screen screen = Screen.PrimaryScreen;
        int screenWidth = screen.WorkingArea.Width;
        int screenHeight = screen.WorkingArea.Height;
        
        this.StartPosition = FormStartPosition.Manual;
        this.Left = screen.WorkingArea.Left + (screenWidth - screenWidth / 2) / 2;
        this.Top = screen.WorkingArea.Top + (screenHeight - screenHeight / 2) / 2;
        this.Width = screenWidth / 2;
        this.Height = screenHeight / 2;
        
        this.MinimumSize = new Size(800, 600);
        this.MaximumSize = new Size(Screen.PrimaryScreen.WorkingArea.Width, Screen.PrimaryScreen.WorkingArea.Height);
        
        this.SizeChanged += OnSizeChanged;
        this.Resize += OnResize;
        
        InitializeComponent();
        LoadData();
        RenderCalendar();
        RenderTodoList();
        RenderProgressTimeline();
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        _scaleFactor = Math.Min(this.Width / _baseWidth, this.Height / _baseHeight);
        _scaleFactor = Math.Max(0.5f, Math.Min(2f, _scaleFactor));
    }

    private void OnResize(object? sender, EventArgs e)
    {
        RenderCalendar();
        RenderTodoList();
        RenderProgressTimeline();
    }

    private float S(float baseSize) => baseSize * _scaleFactor;

    private void InitializeComponent()
    {
        this.Text = "Calendar Todo";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(245, 245, 245);

        this.AutoSize = true;

        Panel upperPanel = new Panel { Dock = DockStyle.Top, Height = (int)S(500) };
        
        int cellWidth = (int)S(65);
        int cellHeight = (int)S(65);
        
        int headerHeight = (int)S(40);
        int dayHeaderHeight = (int)S(30);
        int calendarInnerHeight = headerHeight + dayHeaderHeight + 6 * cellHeight + (int)S(20);
        
        Panel calendarContainer = new Panel { Dock = DockStyle.Left, Width = 7 * cellWidth + (int)S(25), Height = calendarInnerHeight, Padding = new Padding((int)S(10)) };
        calendarContainer.BackColor = Color.White;
        calendarContainer.BorderStyle = BorderStyle.FixedSingle;
        
        Panel calendarHeader = new Panel { Dock = DockStyle.Top, Height = headerHeight };
        
        _prevMonthBtn = new Button { Text = "<", Width = (int)S(35), Height = (int)S(30), Left = (int)S(10) };
        _prevMonthBtn.Click += (s, e) => { _currentMonth = _currentMonth.AddMonths(-1); RenderCalendar(); };
        
        _nextMonthBtn = new Button { Text = ">", Width = (int)S(35), Height = (int)S(30), Left = (int)S(50) };
        _nextMonthBtn.Click += (s, e) => { _currentMonth = _currentMonth.AddMonths(1); RenderCalendar(); };
        
        _monthLabel = new Label { Text = "", Left = (int)S(95), Width = (int)S(200), Height = headerHeight, Font = new Font("Segoe UI", S(14), FontStyle.Bold) };
        
        calendarHeader.Controls.AddRange(new Control[] { _prevMonthBtn, _nextMonthBtn, _monthLabel });
        
        Panel dayHeaderPanel = new Panel { Dock = DockStyle.Top, Height = dayHeaderHeight };
        string[] dayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        int dayCellWidth = (int)S(65);
        for (int i = 0; i < 7; i++)
        {
            _dayHeaders[i] = new Label
            {
                Text = dayNames[i],
                TextAlign = ContentAlignment.MiddleCenter,
                Width = dayCellWidth,
                Height = dayHeaderHeight,
                Left = (int)S(10) + i * dayCellWidth,
                Font = new Font("Segoe UI", S(9), FontStyle.Bold),
                ForeColor = Color.FromArgb(117, 117, 117)
            };
            dayHeaderPanel.Controls.Add(_dayHeaders[i]);
        }
        
        _calendarPanel = new Panel { Dock = DockStyle.Fill };
        
        calendarContainer.Controls.Add(calendarHeader);
        calendarContainer.Controls.Add(dayHeaderPanel);
        calendarContainer.Controls.Add(_calendarPanel);
        
        _todoPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding((int)S(10)) };
        _todoPanel.BackColor = Color.White;
        _todoPanel.BorderStyle = BorderStyle.FixedSingle;
        
        Panel todoHeader = new Panel { Dock = DockStyle.Top, Height = (int)S(70) };
        
        _selectedDateLabel = new Label
        {
            Text = "",
            Left = (int)S(10),
            Top = (int)S(10),
            Width = (int)S(400),
            Height = (int)S(25),
            Font = new Font("Segoe UI", S(12), FontStyle.Bold)
        };
        
        Panel addTodoPanel = new Panel { Top = (int)S(40), Height = (int)S(30), Left = (int)S(10), Width = (int)S(500) };
        
        _newTodoTextBox = new TextBox { Left = 0, Width = (int)S(350), Height = (int)S(25), Font = new Font("Segoe UI", S(10)) };
        _newTodoTextBox.KeyPress += (s, e) => { if (e.KeyChar == '\r') AddTodo(); };
        
        _addTodoBtn = new Button { Text = "+ Add", Left = (int)S(355), Width = (int)S(80), Height = (int)S(25), Font = new Font("Segoe UI", S(10)) };
        _addTodoBtn.Click += (s, e) => AddTodo();
        
        addTodoPanel.Controls.AddRange(new Control[] { _newTodoTextBox, _addTodoBtn });
        
        todoHeader.Controls.AddRange(new Control[] { _selectedDateLabel, addTodoPanel });
        
        _todoListPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoScroll = true, Padding = new Padding(0) };
        
        _todoPanel.Controls.AddRange(new Control[] { todoHeader, _todoListPanel });
        
        upperPanel.Controls.Add(_todoPanel);
        upperPanel.Controls.Add(calendarContainer);
        
        Panel lowerPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding((int)S(10)) };
        lowerPanel.BackColor = Color.White;
        lowerPanel.BorderStyle = BorderStyle.FixedSingle;
        
        Label progressTitle = new Label
        {
            Text = "Progress Timeline",
            Dock = DockStyle.Top,
            Height = (int)S(35),
            Font = new Font("Segoe UI", S(12), FontStyle.Bold),
            Padding = new Padding((int)S(10), 0, 0, 0)
        };
        
        Panel progressContainer = new Panel { Dock = DockStyle.Fill };
        
        _progressHeaderPanel = new Panel { Dock = DockStyle.Top, Height = (int)S(30) };
        _progressContentPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle };
        
        progressContainer.Controls.Add(_progressContentPanel);
        progressContainer.Controls.Add(_progressHeaderPanel);
        
        lowerPanel.Controls.Add(progressContainer);
        lowerPanel.Controls.Add(progressTitle);
        
        this.Controls.Add(lowerPanel);
        this.Controls.Add(upperPanel);
    }

    private void RenderCalendar()
    {
        _monthLabel.Text = _currentMonth.ToString("MMMM yyyy");
        _monthLabel.Font = new Font("Segoe UI", S(14), FontStyle.Bold);
        
        foreach (Control c in _calendarPanel.Controls)
            c.Dispose();
        
        int cellWidth = (int)S(65);
        int cellHeight = (int)S(65);
        
        int daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);
        int firstDayOfWeek = ((int)_currentMonth.DayOfWeek + 6) % 7;
        
        for (int i = 0; i < 42; i++)
        {
            int dayNum = i - firstDayOfWeek + 1;
            bool isCurrentMonth = dayNum >= 1 && dayNum <= daysInMonth;
            
            _calendarCells[i] = new Panel
            {
                Width = cellWidth,
                Height = cellHeight,
                Left = (int)S(10) + (i % 7) * cellWidth,
                Top = (int)S(10) + (i / 7) * cellHeight,
                BackColor = GetCellColor(i, dayNum, isCurrentMonth),
                BorderStyle = BorderStyle.FixedSingle,
                Tag = isCurrentMonth ? new DateTime(_currentMonth.Year, _currentMonth.Month, dayNum) : null
            };
            
            if (isCurrentMonth)
            {
                DateTime cellDate = new DateTime(_currentMonth.Year, _currentMonth.Month, dayNum);
                
                Label dayLabel = new Label
                {
                    Text = dayNum.ToString(),
                    Width = cellWidth,
                    Height = (int)S(20),
                    Top = (int)S(5),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", S(10)),
                    ForeColor = cellDate == DateTime.Today ? Color.Red : 
                                cellDate == _selectedDate ? Color.White : Color.FromArgb(33, 33, 33)
                };
                _calendarCells[i].Controls.Add(dayLabel);
                
                bool hasTodo = _todos.Any(t => t.StartDate.Date == cellDate && !t.IsCompleted);
                if (hasTodo)
                {
                    Label dot = new Label
                    {
                        Text = "●",
                        Width = cellWidth,
                        Height = (int)S(18),
                        Top = (int)S(32),
                        TextAlign = ContentAlignment.MiddleCenter,
                        ForeColor = Color.FromArgb(33, 150, 243),
                        Font = new Font("Segoe UI", S(9))
                    };
                    _calendarCells[i].Controls.Add(dot);
                }
                
                _calendarCells[i].Click += (s, e) => SelectDate(cellDate);
                _calendarCells[i].Cursor = Cursors.Hand;
                
                if (cellDate == _selectedDate)
                {
                    _calendarCells[i].BackColor = Color.FromArgb(74, 144, 217);
                }
                else if (cellDate == DateTime.Today)
                {
                    _calendarCells[i].BackColor = Color.FromArgb(255, 235, 59);
                }
            }
            
            _calendarPanel.Controls.Add(_calendarCells[i]);
        }
    }

    private Color GetCellColor(int index, int dayNum, bool isCurrentMonth)
    {
        if (!isCurrentMonth) return Color.FromArgb(240, 240, 240);
        
        DateTime cellDate = new DateTime(_currentMonth.Year, _currentMonth.Month, dayNum);
        
        if (cellDate == _selectedDate) return Color.FromArgb(74, 144, 217);
        if (cellDate == DateTime.Today) return Color.FromArgb(255, 235, 59);
        
        return index % 7 == 6 || index % 7 == 5 ? Color.FromArgb(250, 250, 250) : Color.White;
    }

    private void SelectDate(DateTime date)
    {
        _selectedDate = date;
        RenderCalendar();
        RenderTodoList();
    }

    private void RenderTodoList()
    {
        _selectedDateLabel.Text = _selectedDate.ToString("dddd, MMMM d, yyyy");
        _selectedDateLabel.Font = new Font("Segoe UI", S(12), FontStyle.Bold);
        
        foreach (Control c in _todoListPanel.Controls)
            c.Dispose();
        
        var dayTodos = _todos.Where(t => t.StartDate.Date == _selectedDate.Date).OrderBy(t => t.IsCompleted).ToList();
        
        int itemHeight = Math.Max(35, (int)S(40));
        int itemWidth = _todoPanel.ClientSize.Width - (int)S(30);
        
        if (dayTodos.Count == 0)
        {
            Label noTodoLabel = new Label
            {
                Text = "Double-click to add a task",
                Width = itemWidth,
                Height = itemHeight,
                ForeColor = Color.FromArgb(117, 117, 117),
                Font = new Font("Segoe UI", S(10)),
                TextAlign = ContentAlignment.MiddleCenter
            };
            noTodoLabel.DoubleClick += (s, e) => StartAddNewTodo();
            _todoListPanel.Controls.Add(noTodoLabel);
            return;
        }
        
        foreach (var todo in dayTodos)
        {
            Panel todoItem = new Panel
            {
                Width = itemWidth,
                Height = itemHeight,
                Margin = new Padding(0, (int)S(3), 0, 0),
                BorderStyle = BorderStyle.FixedSingle
            };
            todoItem.DoubleClick += (s, e) => StartAddNewTodo();
            
            CheckBox checkBox = new CheckBox
            {
                Checked = todo.IsCompleted,
                Left = (int)S(5),
                Top = (int)S(8),
                Width = (int)S(20),
                Height = (int)S(20)
            };
            checkBox.Font = new Font("Segoe UI", S(10));
            checkBox.CheckedChanged += (s, e) =>
            {
                todo.IsCompleted = checkBox.Checked;
                todo.CompletedDate = checkBox.Checked ? DateTime.Today : null;
                SaveData();
                RenderTodoList();
                RenderCalendar();
                RenderProgressTimeline();
            };
            
            Label titleLabel = new Label
            {
                Text = todo.Title,
                Left = (int)S(35),
                Top = (int)S(10),
                Width = (int)S(280),
                ForeColor = todo.IsCompleted ? Color.FromArgb(158, 158, 158) : Color.FromArgb(33, 33, 33),
                Font = new Font("Segoe UI", S(10)),
                Height = (int)S(20)
            };
            if (todo.IsCompleted)
            {
                titleLabel.Font = new Font("Segoe UI", S(10), FontStyle.Strikeout);
            }
            
            Button deleteBtn = new Button
            {
                Text = "✕",
                Left = itemWidth - (int)S(35),
                Top = (int)S(5),
                Width = (int)S(25),
                Height = (int)S(25),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(158, 158, 158),
                Font = new Font("Segoe UI", S(10))
            };
            deleteBtn.Click += (s, e) =>
            {
                _todos.Remove(todo);
                SaveData();
                RenderTodoList();
                RenderCalendar();
                RenderProgressTimeline();
            };
            
            todoItem.Controls.AddRange(new Control[] { checkBox, titleLabel, deleteBtn });
            _todoListPanel.Controls.Add(todoItem);
        }
        
        Panel addItemHint = new Panel
        {
            Width = itemWidth,
            Height = itemHeight,
            Margin = new Padding(0, (int)S(5), 0, 0)
        };
        Label hintLabel = new Label
        {
            Text = "Double-click to add new task",
            Width = itemWidth,
            Height = itemHeight,
            ForeColor = Color.FromArgb(180, 180, 180),
            Font = new Font("Segoe UI", S(9), FontStyle.Italic),
            TextAlign = ContentAlignment.MiddleCenter
        };
        hintLabel.DoubleClick += (s, e) => StartAddNewTodo();
        addItemHint.Controls.Add(hintLabel);
        _todoListPanel.Controls.Add(addItemHint);
    }

    private void StartAddNewTodo()
    {
        _newTodoTextBox.Focus();
    }

    private void AddTodo()
    {
        string title = _newTodoTextBox.Text.Trim();
        if (string.IsNullOrEmpty(title)) return;
        
        _todos.Add(new TodoItem
        {
            Title = title,
            StartDate = _selectedDate,
            IsCompleted = false
        });
        
        _newTodoTextBox.Clear();
        SaveData();
        RenderTodoList();
        RenderCalendar();
        RenderProgressTimeline();
    }

    private void RenderProgressTimeline()
    {
        foreach (Control c in _progressHeaderPanel.Controls)
            c.Dispose();
        foreach (Control c in _progressContentPanel.Controls)
            c.Dispose();
        
        DateTime startDate = DateTime.Today.AddDays(-14);
        DateTime endDate = DateTime.Today.AddDays(13);
        _timelineDates = Enumerable.Range(0, (int)(endDate - startDate).TotalDays + 1)
            .Select(d => startDate.AddDays(d)).ToList();
        
        int headerHeight = Math.Max(25, (int)S(30));
        int cellWidth = Math.Max(30, (int)S(40));
        int rowHeight = Math.Max(30, (int)S(35));
        int labelWidth = Math.Max(80, (int)S(100));
        
        _progressHeaderPanel.Height = headerHeight;
        
        for (int i = 0; i < _timelineDates.Count; i++)
        {
            Label dateLabel = new Label
            {
                Text = _timelineDates[i].Day.ToString(),
                Width = cellWidth,
                Height = headerHeight,
                Left = labelWidth + i * cellWidth,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", S(8)),
                ForeColor = _timelineDates[i] == DateTime.Today ? Color.Red : 
                            _timelineDates[i] == _selectedDate ? Color.Blue : Color.FromArgb(117, 117, 117),
                BorderStyle = BorderStyle.FixedSingle
            };
            _progressHeaderPanel.Controls.Add(dateLabel);
        }
        
        var incompleteTodos = _todos.Where(t => !t.IsCompleted).OrderBy(t => t.StartDate).ToList();
        
        for (int row = 0; row < incompleteTodos.Count; row++)
        {
            var todo = incompleteTodos[row];
            Panel rowPanel = new Panel
            {
                Width = labelWidth + _timelineDates.Count * cellWidth,
                Height = rowHeight,
                Top = row * rowHeight,
                Left = 0,
                BorderStyle = BorderStyle.FixedSingle
            };
            
            Label todoLabel = new Label
            {
                Text = todo.Title.Length > 12 ? todo.Title.Substring(0, 12) + "..." : todo.Title,
                Width = labelWidth,
                Height = rowHeight,
                Left = 0,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", S(9)),
                ForeColor = Color.FromArgb(33, 33, 33),
                Padding = new Padding((int)S(5), 0, 0, 0),
                BorderStyle = BorderStyle.FixedSingle
            };
            rowPanel.Controls.Add(todoLabel);
            
            for (int col = 0; col < _timelineDates.Count; col++)
            {
                DateTime cellDate = _timelineDates[col];
                Panel cellPanel = new Panel
                {
                    Width = cellWidth,
                    Height = rowHeight,
                    Left = labelWidth + col * cellWidth,
                    BorderStyle = BorderStyle.FixedSingle
                };
                
                if (cellDate == todo.StartDate.Date)
                {
                    Label circle = new Label
                    {
                        Text = "●",
                        Width = cellWidth,
                        Height = rowHeight,
                        TextAlign = ContentAlignment.MiddleCenter,
                        ForeColor = Color.FromArgb(33, 150, 243),
                        Font = new Font("Segoe UI", S(14))
                    };
                    cellPanel.Controls.Add(circle);
                }
                else if (cellDate > todo.StartDate.Date && cellDate <= DateTime.Today)
                {
                    cellPanel.BackColor = Color.FromArgb(33, 150, 243);
                }
                else if (cellDate < todo.StartDate.Date)
                {
                    cellPanel.BackColor = Color.FromArgb(240, 240, 240);
                }
                
                rowPanel.Controls.Add(cellPanel);
            }
            
            _progressContentPanel.Controls.Add(rowPanel);
        }
        
        var completedTodos = _todos.Where(t => t.IsCompleted).ToList();
        for (int row = 0; row < completedTodos.Count; row++)
        {
            var todo = completedTodos[row];
            Panel rowPanel = new Panel
            {
                Width = labelWidth + _timelineDates.Count * cellWidth,
                Height = rowHeight,
                Top = (incompleteTodos.Count + row) * rowHeight,
                Left = 0,
                BackColor = Color.FromArgb(240, 240, 240),
                BorderStyle = BorderStyle.FixedSingle
            };
            
            Label todoLabel = new Label
            {
                Text = (todo.Title.Length > 12 ? todo.Title.Substring(0, 12) + "..." : todo.Title) + " ✓",
                Width = labelWidth + (int)S(50),
                Height = rowHeight,
                Left = 0,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", S(9)),
                ForeColor = Color.FromArgb(158, 158, 158),
                Padding = new Padding((int)S(5), 0, 0, 0),
                BorderStyle = BorderStyle.FixedSingle
            };
            rowPanel.Controls.Add(todoLabel);
            
            _progressContentPanel.Controls.Add(rowPanel);
        }
        
        _progressContentPanel.Width = labelWidth + _timelineDates.Count * cellWidth;
    }

    private void LoadData()
    {
        try
        {
            if (File.Exists(DataFile))
            {
                string json = File.ReadAllText(DataFile);
                _todos = JsonSerializer.Deserialize<List<TodoItem>>(json) ?? new List<TodoItem>();
            }
        }
        catch
        {
            _todos = new List<TodoItem>();
        }
    }

    private void SaveData()
    {
        try
        {
            string json = JsonSerializer.Serialize(_todos, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(DataFile, json);
        }
        catch { }
    }
}
