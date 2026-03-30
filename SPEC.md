# Calendar Todo Application Specification

## 1. Project Overview

- **Project Name**: CalendarTodo
- **Type**: Windows Desktop Application (WinForms)
- **Core Functionality**: A calendar-based schedule management tool with calendar view, todo list per date, and progress timeline
- **Target Users**: Personal productivity users who need to track daily tasks

## 2. UI/UX Specification

### 2.1 Layout Structure

```
+--------------------------------------------------+
|  Title Bar (Native Windows)                      |
+--------------------------------------------------+
|  Upper Section (60% height)                     |
|  +------------------------+-------------------+  |
|  | Calendar View          | Todo List Panel   |  |
|  | (7x6 = 42 cells)       |                   |  |
|  |                        | - Add new todo    |  |
|  |                        | - List of todos   |  |
|  |                        | for selected date |  |
|  +------------------------+-------------------+  |
+--------------------------------------------------+
|  Lower Section (40% height)                     |
|  Progress/Timeline View                          |
|  - Header: Time axis (dates)                     |
|  - Rows: One per incomplete todo                 |
|  - Start date: Circle marker                     |
|  - Incomplete days: Blue                         |
|  - Completed: Entire row gray                    |
+--------------------------------------------------+
```

### 2.2 Visual Design

- **Color Palette**:
  - Background: #F5F5F5
  - Calendar cells: #FFFFFF
  - Calendar cell border: #E0E0E0
  - Selected date: #4A90D9 (Blue)
  - Today highlight: #FFEB3B (Yellow)
  - Incomplete task marker: #2196F3 (Blue)
  - Completed task: #9E9E9E (Gray)
  - Text primary: #212121
  - Text secondary: #757575

- **Typography**:
  - Font: Segoe UI
  - Calendar header: 14pt Bold
  - Calendar day: 10pt
  - Todo items: 10pt
  - Timeline: 9pt

- **Spacing**:
  - Panel padding: 10px
  - Cell gap: 2px
  - Section gap: 10px

### 2.3 Components

1. **Calendar Grid** (7 columns x 6 rows = 42 cells)
   - Header row: Mon-Sun labels
   - Each cell shows day number
   - Hover: Light blue background
   - Selected: Blue background with white text
   - Has todos indicator: Small dot

2. **Todo List Panel**
   - Date header showing selected date
   - Add button (+)
   - Todo item list with:
     - Checkbox for completion
     - Todo text
     - Delete button

3. **Progress/Timeline View**
   - Header row: Shows dates (past 30 days + future)
   - Row per todo item
   - Start date cell: Circle marker (●)
   - Days until completion (if incomplete): Blue fill
   - Completed rows: All gray

## 3. Functional Specification

### 3.1 Core Features

1. **Calendar Navigation**
   - Show current month by default
   - Previous/Next month buttons
   - Click any date to select it

2. **Todo Management**
   - Add new todo for selected date
   - Mark todo as complete/incomplete
   - Delete todo
   - Persist todos to JSON file

3. **Progress Timeline**
   - Auto-generate timeline based on all todos
   - Show incomplete todos as rows
   - Circle at start date
   - Blue marking for each day until today (if incomplete)
   - Gray marking when completed

### 3.2 Data Model

```csharp
public class TodoItem
{
    public string Id { get; set; }
    public string Title { get; set; }
    public DateTime StartDate { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedDate { get; set; }
}
```

### 3.3 Data Storage

- JSON file: `todos.json` in application directory
- Auto-save on changes
- Auto-load on startup

## 4. Acceptance Criteria

1. Calendar displays 42 cells correctly for any month
2. Clicking a date updates the todo list panel
3. Can add, complete, and delete todos
4. Progress view shows all incomplete todos
5. Start date has circle marker
6. Incomplete days are marked blue
7. Completed todos show gray row
8. Data persists between sessions
9. Application runs without errors
