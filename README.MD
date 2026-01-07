# Pocket sheet calculator 

Pocket sheet calculator is a symbolic calculation text editor in c# / WPF. 

Main window has a menu FILE with _open, _save, _quit.

Top right is an button EVALUATE.

Main windows is a multiline text input filling the screen. 

Each line is then evalued in a symbolic calculator: 

```
x = 4
y = 7 
x + y -> 

```
given this input x+y is evalued in a symbolic calculator and the -> is appended with the value (in this case 11).

It uses a c# Symbolic calculation library (suggestion is AngouriMath but any well supported, well documented open symbolic calc library is accepted.)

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

### Buttons

- **EVALUATE**: Evaluates all lines and appends results after `->` markers
- **CLEAR**: Removes all results after `->` markers (keeps the markers)