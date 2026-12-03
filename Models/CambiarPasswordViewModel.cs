using System.ComponentModel.DataAnnotations;

namespace gimnasio.Models;

public class CambiarPasswordViewModel
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual.")]
    [StringLength(1024)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string PasswordActual { get; set; } = "";

    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [StringLength(128, MinimumLength = 12,
        ErrorMessage = "La contraseña debe tener entre 12 y 128 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string PasswordNueva { get; set; } = "";

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(PasswordNueva),
        ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmarPassword { get; set; } = "";
}