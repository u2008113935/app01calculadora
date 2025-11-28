using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace appcalculadora_v01
{
    public partial class MainPage : ContentPage
    {
        // Texto que se muestra en el display principal (string para conservar formato)
        string display = "0";

        // Expresión en memoria (ej: "722+705+712+")
        string expression = "";

        // Operando y operador pendientes
        double? previous;
        string pendingOp;

        // Indica si el siguiente dígito debe reemplazar el display
        bool isNewEntry = true;

        public MainPage()
        {
            InitializeComponent();
            SetDisplay(display);
            UpdateMemoryLabel();
        }

        // Actualiza el display principal
        void SetDisplay(string s)
        {
            display = s;
            DisplayLabel.Text = display;
        }

        // Actualiza la línea superior (expresión en memoria)
        void UpdateMemoryLabel()
        {
            MemoryLabel.Text = expression;
        }

        // Intenta parsear el display a double usando cultura invariante o actual
        bool TryParseDisplay(out double v) =>
            double.TryParse(display, NumberStyles.Any, CultureInfo.InvariantCulture, out v)
            || double.TryParse(display, NumberStyles.Any, CultureInfo.CurrentCulture, out v);

        // Obtiene el CommandParameter o el Text del botón
        string Param(object sender) => (sender as Button)?.CommandParameter?.ToString() ?? (sender as Button)?.Text ?? "";

        // Aplica operación básica
        double ApplyOp(double a, double b, string op) => op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => a / b,
            _ => b
        };

        // --- Números: actualiza el display (no toca la expresión en memoria) ---
        private void OnNumberClicked(object sender, EventArgs e)
        {
            var key = Param(sender);

            if (isNewEntry)
            {
                // Nuevo número: reemplaza el display
                SetDisplay(key == "00" ? "0" : key);
                isNewEntry = false;
            }
            else
            {
                // Concatenar según tipo de tecla
                if (key == "00")
                    SetDisplay(display == "0" ? "0" : display + "00");
                else if (key == ".")
                {
                    if (!display.Contains(".") && !display.Contains(","))
                        SetDisplay(display + ".");
                }
                else
                    SetDisplay(display == "0" ? key : display + key);
            }
        }

        // --- Operadores: actualizar expresión en memoria y cálculo parcial ---
        private void OnOperationClicked(object sender, EventArgs e)
        {
            var op = Param(sender);
            double cur;

            // Si podemos parsear el número actual:
            if (TryParseDisplay(out cur))
            {
                if (previous != null && pendingOp != null && !isNewEntry)
                {
                    // Hay operación pendiente y el usuario acaba de introducir un número:
                    // calcular resultado parcial (left-to-right) y añadir "<número><op>" a la expresión.
                    previous = ApplyOp(previous.Value, cur, pendingOp);
                    SetDisplay(previous.Value.ToString("G", CultureInfo.CurrentCulture));
                    expression += cur.ToString("G", CultureInfo.CurrentCulture) + op;
                }
                else if (previous != null && isNewEntry)
                {
                    // Usuario pulsa operadores repetidos: reemplazar el último operador en la expresión
                    if (!string.IsNullOrEmpty(expression))
                        expression = expression.Substring(0, expression.Length - 1) + op;
                    else
                        expression = previous.Value.ToString("G", CultureInfo.CurrentCulture) + op;
                }
                else
                {
                    // Primera operación: guardar operando y comenzar expresión
                    previous = cur;
                    expression = cur.ToString("G", CultureInfo.CurrentCulture) + op;
                }
            }
            else
            {
                // No se pudo parsear (ej. usuario pulsó operador varias veces sin número entre ellos)
                // simplemente reemplazamos último operador si existe
                if (!string.IsNullOrEmpty(expression) && isNewEntry)
                    expression = expression.Substring(0, expression.Length - 1) + op;
            }

            // marcar estado y actualizar labels
            pendingOp = op;
            isNewEntry = true;
            UpdateMemoryLabel();
        }

        // --- Controles: AC, %, DEL ---
        private void OnControlClicked(object sender, EventArgs e)
        {
            var cmd = Param(sender);
            switch (cmd)
            {
                case "AC":
                    // limpiar todo: display y memoria
                    previous = null;
                    pendingOp = null;
                    expression = "";
                    isNewEntry = true;
                    SetDisplay("0");
                    UpdateMemoryLabel();
                    break;

                case "%":
                    // convertir valor actual a porcentaje
                    if (TryParseDisplay(out double v))
                    {
                        SetDisplay((v / 100.0).ToString("G", CultureInfo.CurrentCulture));
                        isNewEntry = true;
                    }
                    break;

                case "DEL":
                    // backspace en display (no tocamos la expresión completa)
                    if (!isNewEntry)
                        SetDisplay(display.Length <= 1 ? "0" : display.Substring(0, display.Length - 1));
                    break;
            }
        }

        // --- Igual: ejecutar la operación pendiente, mostrar resultado y limpiar memoria ---
        private void OnEqualClicked(object sender, EventArgs e)
        {
            if (pendingOp == null || previous == null || !TryParseDisplay(out double cur)) return;

            if (pendingOp == "/" && Math.Abs(cur) < 1e-12)
            {
                DisplayAlert("Error", "No se puede dividir entre cero.", "OK");
                return;
            }

            // añadir el último número a la expresión para mostrarla completa (opcional)
            expression += cur.ToString("G", CultureInfo.CurrentCulture);

            var result = ApplyOp(previous.Value, cur, pendingOp);
            SetDisplay(result.ToString("G", CultureInfo.CurrentCulture));

            // Mostrar la expresión tal cual (sin "= resultado")
            UpdateMemoryLabel(); // deja MemoryLabel con la expresión original

            // Mantener la expresión (no la borramos).
            previous = null;
            pendingOp = null;
            isNewEntry = true;

            // limpiar estado para nuevos cálculos
            //previous = null;
            //pendingOp = null;
            //isNewEntry = true;
            // Puedes mantener la expresión o limpiarla; aquí la limpiamos:
            //expression = "";
            //UpdateMemoryLabel();
        }
    }
}