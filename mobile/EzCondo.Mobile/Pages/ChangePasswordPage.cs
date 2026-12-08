using EzCondo.Mobile.Contracts;

namespace EzCondo.Mobile.Pages;

public sealed class ChangePasswordPage : ContentPage
{
    public ChangePasswordPage(string email)
    {
        Title = "Đổi mật khẩu";
        BackgroundColor = Ui.Background;
        var currentField = Ui.PasswordField("Mật khẩu hiện tại", "Nhập mật khẩu hiện tại", out var current, 256);
        var nextField = Ui.PasswordField("Mật khẩu mới", "Nhập mật khẩu mới", out var next);
        var confirmationField = Ui.PasswordField("Xác nhận mật khẩu mới", "Nhập lại mật khẩu mới", out var confirmation);
        current.ReturnType = ReturnType.Next;
        next.ReturnType = ReturnType.Next;
        current.Completed += (_, _) => next.Focus();
        next.Completed += (_, _) => confirmation.Focus();

        var save = Ui.Action("Lưu mật khẩu mới", async () =>
        {
            if (string.IsNullOrEmpty(current.Text))
                throw new InvalidOperationException("Vui lòng nhập mật khẩu hiện tại.");
            if (next.Text is not { Length: >= 12 } newPassword)
                throw new InvalidOperationException("Mật khẩu mới cần ít nhất 12 ký tự.");
            if (newPassword != confirmation.Text)
                throw new InvalidOperationException("Mật khẩu xác nhận chưa khớp.");

            await App.Api.ChangePassword(new ChangePasswordDto(current.Text, newPassword, confirmation.Text));
            current.Text = next.Text = confirmation.Text = "";
            App.Api.SignOut();
            await DisplayAlert("Đã đổi mật khẩu", "Vui lòng đăng nhập lại bằng mật khẩu mới.", "Đăng nhập lại");
            App.ShowLogin(email);
        });
        var body = Ui.Stack(Ui.Card(
            currentField, nextField,
            Ui.Text("Ít nhất 12 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.", 13, Ui.Muted),
            confirmationField, save));
        body.Padding = 16;
        Content = new ScrollView { Content = body };
    }
}
