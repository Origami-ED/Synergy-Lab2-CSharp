using System.ComponentModel.DataAnnotations;

namespace Lab2_Part3
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string PassHash { get; set; } = string.Empty;
    }

    public class UserRequest
    {
        [Required, StringLength(100)]
        public string Login { get; set; } = string.Empty;

        // В учебном API принимается готовый SHA-256 в шестнадцатеричном виде.
        [Required, RegularExpression("^[0-9a-fA-F]{64}$",
            ErrorMessage = "PassHash должен содержать 64 шестнадцатеричных символа.")]
        public string PassHash { get; set; } = string.Empty;
    }
}
