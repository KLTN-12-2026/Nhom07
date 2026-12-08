namespace EzCondo.Mobile.Pages;

public sealed class LoginPage : ContentPage
{
    public LoginPage(string? prefilledEmail = null)
    {
        BackgroundColor = Ui.Background;
        NavigationPage.SetHasNavigationBar(this, false);

        var email = Ui.Entry("ten@email.com", 254);
        email.Text = prefilledEmail;
        email.Keyboard = Keyboard.Email;
        email.ReturnType = ReturnType.Next;
        var passwordField = Ui.PasswordField("Mật khẩu", "Nhập mật khẩu", out var password, 256);
        email.Completed += (_, _) => password.Focus();

        var signIn = Ui.Action("Đăng nhập", async () =>
        {
            var address = Ui.Required(email.Text, 3, "Email");
            var enteredPassword = password.Text;
            if (string.IsNullOrEmpty(enteredPassword))
                throw new InvalidOperationException("Vui lòng nhập mật khẩu.");

            await App.Api.GetServerInfo();
            await App.Api.SignIn(address, enteredPassword);
            password.Text = "";
            App.ShowHome();
        });

        var form = Ui.Card(Ui.Text("Đăng nhập", 24, bold: true),
            Ui.Field("Email", email), passwordField, signIn);
        var invitation = Ui.Action("Kích hoạt tài khoản từ lời mời",
            () => Navigation.PushAsync(new ActivateInvitationPage()), true);
        var brand = Ui.Hero(Ui.IconBadge("\ue7f1", Colors.White, Ui.Primary),
            Ui.Text("EzCondo", 32, Colors.White, true),
            Ui.Text("Kết nối với chung cư của bạn", 15, Ui.BlueLight));
        var body = Ui.Stack(brand, form, invitation);
        body.Spacing = 20;
        body.Padding = new Thickness(20, 28, 20, 24);
        body.MaximumWidthRequest = 480;
        Content = new ScrollView { Content = body };
    }
}
