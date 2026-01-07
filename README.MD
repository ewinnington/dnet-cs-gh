# Pocket sheet calculator 

Pocket sheet calculator is a symbolic calculation text editor in C# / WPF. It combines a lightweight editor with powerful symbolic math capabilities.

Main window has menus for FILE, EDIT, VIEW, and TOOLS. Buttons for CLEAR and EVALUATE are in the top right.

A status bar at the bottom shows file save status and the count of active variables.

Main window is a multiline text input filling the screen with full undo/redo support and dynamic theme switching.

Each line is then evaluated in a symbolic calculator: 

```
x = 4
y = 7 
x + y -> 11
```

It uses AngouriMath, a well-supported C# symbolic calculation library.

## Examples

### Variable Assignment and Expression Evaluation

```
x = 4
y = 7
x + y -> 11
x * y -> 28
x^2 + y^2 -> 65
```

### Arithmetic Operations

```
2 + 3 * 4 -> 14
(2 + 3) * 4 -> 20
2^10 -> 1024
sqrt(144) -> 12
```

### Solving Equations (First Real Root)

Use the syntax `equation; variable ->` to solve for a variable:

```
x^2 + 7 = 43; x -> 6
2*x + 3 = 11; x -> 4
x + 5 = 10; x -> 5
v^2 + 8 = 89; v -> 9
```

### Solving Equations (All Roots)

Use bracket notation `[variable]` to get all roots (real and complex):

```
x^2 - 36 = 0; [x] -> {6, -6}
x^2 - 25 = 0; [x] -> {5, -5}
x^2 + 4 = 0; [x] -> {0 + 2i, 0 - 2i}
2*x + 6 = 0; [x] -> {-3}
```

### Using Variables in Equations

```
a = 10
b = 5
a + b -> 15
a * b -> 50
a / b -> 2
```

### Comments

Use `#` or `//` to add comments. Comments are skipped during evaluation:

```
# Calculate compound interest
principal = 1000
rate = 5
years = 2

# Formula: P * (1 + r)^n
principal * (1 + rate/100)^years -> 1102.5
```

### Buttons

- **EVALUATE** (F5): Evaluates all lines and appends results after `->` markers
- **CLEAR** (F9): Removes all results after `->` markers (keeps the markers)

### Keyboard Shortcuts

- **Ctrl+N**: New file
- **Ctrl+O**: Open file
- **Ctrl+S**: Save file
- **Ctrl+F**: Find
- **Ctrl+H**: Find and Replace
- **Ctrl+,**: Settings
- **F5**: Evaluate all expressions
- **F9**: Clear all results
- **Ctrl+Z**: Undo
- **Ctrl+Y**: Redo
- **Alt+F4**: Quit

### Features

#### File Management
- **Auto-save**: Files are automatically backed up every 60 seconds to prevent data loss
- **Recent Files**: Quick access to up to 10 recently opened files from the File menu
- **Unsaved Changes Warning**: Prompts to save when closing or opening a new file
- **UTF-8 Support**: Properly handles international characters and symbols

#### Editor Features
- **Full Undo/Redo**: 100-level undo buffer for all text edits
- **Find/Replace Dialog** (Ctrl+F, Ctrl+H): Search and replace with case-insensitive matching
- **Comments**: Lines starting with `#` or `//` are treated as comments and skipped during evaluation
- **Status Bar**: Shows file save status ("Saved" or "Modified") and current variable count

#### Theming
- **Light and Dark Modes**: Switch between light and dark themes from the VIEW menu
- **Customizable Font Size**: Adjust editor font size from 8pt to 28pt in Settings (Ctrl+,)
- **Theme Persistence**: Your theme and font size preferences are saved automatically

#### Evaluation
- **Expression Evaluation**: Calculate mathematical expressions with the `->` marker
- **Variable Assignment**: Define variables and use them in subsequent expressions
- **Equation Solving**: Solve equations for variables using `;` separator syntax
- **Multiple Roots**: Use `[variable]` syntax to get all real and complex roots