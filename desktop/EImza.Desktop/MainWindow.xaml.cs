using System.IO;
using System.Windows;
using EImza.Core.Pki;
using EImza.Desktop.Core;
using Microsoft.Win32;

namespace EImza.Desktop;

public partial class MainWindow : Window
{
    private AppState State => AppState.Current;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void LoginClick(object sender, RoutedEventArgs e)
    {
        try
        {
            State.Connect(BaseUrlBox.Text.Trim());
            var result = await State.Api!.LoginAsync(UsernameBox.Text.Trim(), PasswordBox1.Password);
            LoginStatus.Text = result.MustChangePassword
                ? "Giriş başarılı. (Not: başlangıç parolasını değiştirmeniz önerilir.)"
                : "Giriş başarılı.";
        }
        catch (Exception ex)
        {
            LoginStatus.Text = "Giriş başarısız: " + ex.Message;
        }
    }

    private void BrowsePfxClick(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "PFX (*.pfx)|*.pfx", FileName = "root-ca.pfx", OverwritePrompt = false, CheckFileExists = false };
        if (dlg.ShowDialog() == true) PfxPathBox.Text = dlg.FileName;
    }

    private async void CreateCaClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(CaStatus)) return;
        try
        {
            State.RootCa = await State.Enroll!.CreateAndRegisterRootCaAsync(
                CaNameBox.Text.Trim(), PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Kök CA oluşturuldu, PFX kaydedildi ve açık sertifikası sunucuya kaydedildi.";
        }
        catch (Exception ex)
        {
            CaStatus.Text = "Hata: " + ex.Message;
        }
    }

    private void LoadCaClick(object sender, RoutedEventArgs e)
    {
        try
        {
            State.RootCa = RootCaStore.Load(PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Mevcut kök CA yüklendi.";
        }
        catch (Exception ex)
        {
            CaStatus.Text = "Yüklenemedi: " + ex.Message;
        }
    }

    private void BrowseVisualClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Görsel (*.png;*.jpg)|*.png;*.jpg" };
        if (dlg.ShowDialog() == true) VisualPathBox.Text = dlg.FileName;
    }

    private void BrowseFlashClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Flash (USB) klasörünü seçin" };
        if (dlg.ShowDialog() == true) FlashPathBox.Text = dlg.FolderName;
    }

    private async void EnrollClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(EnrollStatus)) return;
        if (State.RootCa is null) { EnrollStatus.Text = "Önce 2. sekmede kök CA oluşturun/yükleyin."; return; }

        var pin = PinBox.Password;
        if (pin.Length != 8 || !pin.All(char.IsDigit)) { EnrollStatus.Text = "PIN 8 haneli sayı olmalı."; return; }
        if (!int.TryParse(ValidityBox.Text.Trim(), out var years) || years <= 0) { EnrollStatus.Text = "Geçerlilik yılı geçersiz."; return; }
        if (string.IsNullOrWhiteSpace(FlashPathBox.Text)) { EnrollStatus.Text = "Flash klasörü seçin."; return; }

        try
        {
            var visual = !string.IsNullOrWhiteSpace(VisualPathBox.Text) && File.Exists(VisualPathBox.Text)
                ? await File.ReadAllBytesAsync(VisualPathBox.Text)
                : [];

            var req = new EnrollmentRequest(
                FullNameBox.Text.Trim(), IdentifierBox.Text.Trim(), EmailBox.Text.Trim(),
                pin, years, visual, FlashPathBox.Text.Trim());

            var result = await State.Enroll!.EnrollUserAsync(State.RootCa, req);
            EnrollStatus.Text = $"Tamam. Kullanıcı ve sertifika oluşturuldu, flash hazırlandı.\n" +
                                $"userId: {result.UserId}\nsertifika: {result.CertificateId}";
        }
        catch (Exception ex)
        {
            EnrollStatus.Text = "Hata: " + ex.Message;
        }
    }

    private async void RefreshUsersClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(UsersStatus)) return;
        try
        {
            UsersGrid.ItemsSource = await State.Api!.ListUsersAsync();
            UsersStatus.Text = "";
        }
        catch (Exception ex)
        {
            UsersStatus.Text = "Hata: " + ex.Message;
        }
    }

    private async void RevokeClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(UsersStatus)) return;
        if (!Guid.TryParse(RevokeCertIdBox.Text.Trim(), out var certId)) { UsersStatus.Text = "Geçerli bir sertifika kimliği girin."; return; }
        try
        {
            await State.Api!.RevokeCertificateAsync(certId, RevokeReasonBox.Text.Trim());
            UsersStatus.Text = "Sertifika iptal edildi.";
        }
        catch (Exception ex)
        {
            UsersStatus.Text = "Hata: " + ex.Message;
        }
    }

    private bool RequireLogin(System.Windows.Controls.TextBlock status)
    {
        if (State.IsConnected) return true;
        status.Text = "Önce 1. sekmeden giriş yapın.";
        return false;
    }
}
