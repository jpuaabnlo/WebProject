using System.ComponentModel.DataAnnotations;

namespace TiendaWeb2.Services;

// Los campos de la tienda no admiten HTML.
public class TextoPlanoAttribute(int minimo = 0) : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return minimo == 0;
        string texto = value.ToString()!.Trim();
        ErrorMessage = $"Usa texto sin etiquetas y al menos {minimo} caracteres.";
        return texto.Length >= minimo && !texto.Any(c => c is '<' or '>' || char.IsControl(c));
    }
}
