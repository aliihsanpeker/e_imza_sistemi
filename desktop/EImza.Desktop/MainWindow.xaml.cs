using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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

    // ---- 1) Giriş ----
    private async void LoginClick(object sender, RoutedEventArgs e)
    {
        try
        {
            State.Connect(BaseUrlBox.Text.Trim());
            var result = await State.Api!.LoginAsync(UsernameBox.Text.Trim(), PasswordBox1.Password);

            // "Adminler" sekmesi yalnızca süper admine; "Loglar" admin + süper admine görünür.
            AdminTab.Visibility = State.Api.IsSuperAdmin ? Visibility.Visible : Visibility.Collapsed;
            LogTab.Visibility = Visibility.Visible;

            var roleLabel = State.Api.IsSuperAdmin ? "süper admin" : "admin";
            LoginStatus.Text = result.MustChangePassword
                ? $"Giriş başarılı ({roleLabel}). (Not: başlangıç parolasını değiştirmeniz önerilir.)"
                : $"Giriş başarılı ({roleLabel}).";
        }
        catch (Exception ex) { LoginStatus.Text = "Giriş başarısız: " + ex.Message; }
    }

    // ---- 2) Kök CA ----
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
            State.RootCa = await State.Enroll!.CreateAndRegisterRootCaAsync(CaNameBox.Text.Trim(), PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Kök CA oluşturuldu, PFX kaydedildi ve açık sertifikası sunucuya kaydedildi.";
        }
        catch (Exception ex) { CaStatus.Text = "Hata: " + ex.Message; }
    }

    private void LoadCaClick(object sender, RoutedEventArgs e)
    {
        try
        {
            State.RootCa = RootCaStore.Load(PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Mevcut kök CA yüklendi.";
        }
        catch (Exception ex) { CaStatus.Text = "Yüklenemedi: " + ex.Message; }
    }

    // ---- 3) Kullanıcı kaydı ----
    private void BrowseVisualClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Görsel (*.png;*.jpg)|*.png;*.jpg" };
        if (dlg.ShowDialog() == true) VisualPathBox.Text = dlg.FileName;
    }

    private void ClearCanvasClick(object sender, RoutedEventArgs e) => SignatureCanvas.Strokes.Clear();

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
            byte[] visual;
            if (SignatureCanvas.Strokes.Count > 0)
                visual = ExportCanvasPng(SignatureCanvas);
            else if (!string.IsNullOrWhiteSpace(VisualPathBox.Text) && File.Exists(VisualPathBox.Text))
                visual = await File.ReadAllBytesAsync(VisualPathBox.Text);
            else
                visual = [];

            var req = new EnrollmentRequest(FullNameBox.Text.Trim(), IdentifierBox.Text.Trim(), EmailBox.Text.Trim(),
                pin, years, visual, FlashPathBox.Text.Trim());

            var result = await State.Enroll!.EnrollUserAsync(State.RootCa, req);
            EnrollStatus.Text = $"Tamam. Kullanıcı ve sertifika oluşturuldu, flash hazırlandı.\n" +
                                $"userId: {result.UserId}\nsertifika: {result.CertificateId}";
        }
        catch (Exception ex) { EnrollStatus.Text = "Hata: " + ex.Message; }
    }

    // ---- 4) Kullanıcılar / iptal ----
    private async void RefreshUsersClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(UsersStatus)) return;
        try { UsersGrid.ItemsSource = await State.Api!.ListUsersAsync(); UsersStatus.Text = ""; }
        catch (Exception ex) { UsersStatus.Text = "Hata: " + ex.Message; }
    }

    private async void RevokeClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(UsersStatus)) return;
        if (!Guid.TryParse(RevokeCertIdBox.Text.Trim(), out var certId)) { UsersStatus.Text = "Geçerli bir sertifika kimliği girin."; return; }
        try { await State.Api!.RevokeCertificateAsync(certId, RevokeReasonBox.Text.Trim()); UsersStatus.Text = "Sertifika iptal edildi."; }
        catch (Exception ex) { UsersStatus.Text = "Hata: " + ex.Message; }
    }

    // ---- 5) Belge imzala (imzacı) ----
    private void BrowseSignFlashClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Flash (USB) klasörünü seçin" };
        if (dlg.ShowDialog() == true) SignFlashBox.Text = dlg.FolderName;
    }

    private void BrowseSignPdfClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "PDF (*.pdf)|*.pdf" };
        if (dlg.ShowDialog() == true) SignPdfBox.Text = dlg.FileName;
    }

    private async void SignDocumentClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SignFlashBox.Text)) { SignStatus.Text = "Flash klasörü seçin."; return; }
        if (!File.Exists(SignPdfBox.Text)) { SignStatus.Text = "Geçerli bir PDF seçin."; return; }
        var pin = SignPinBox.Password;
        if (pin.Length != 8 || !pin.All(char.IsDigit)) { SignStatus.Text = "PIN 8 haneli sayı olmalı."; return; }
        if (!int.TryParse(SignPageBox.Text, out var page) ||
            !int.TryParse(SignXBox.Text, out var x) || !int.TryParse(SignYBox.Text, out var y) ||
            !int.TryParse(SignWBox.Text, out var w) || !int.TryParse(SignHBox.Text, out var h))
        { SignStatus.Text = "Konum değerleri tam sayı olmalı."; return; }

        try
        {
            var http = new HttpClient { BaseAddress = new Uri(SignBaseUrlBox.Text.Trim()) };
            var signing = new SigningService(new ApiClient(http));
            var pdf = await File.ReadAllBytesAsync(SignPdfBox.Text);
            var placement = new SignaturePlacement(page, x, y, w, h);

            var result = await signing.SignPdfAsync(SignFlashBox.Text.Trim(), pin, pdf, placement, Path.GetFileName(SignPdfBox.Text));

            var dlg = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = Path.GetFileNameWithoutExtension(SignPdfBox.Text) + "-imzali.pdf"
            };
            if (dlg.ShowDialog() == true)
            {
                await File.WriteAllBytesAsync(dlg.FileName, result.SignedPdf);
                SignStatus.Text = $"İmzalandı ve kaydedildi.\nimza kaydı: {result.SignatureId}\nDosya: {dlg.FileName}";
            }
            else
            {
                SignStatus.Text = $"İmzalandı (kayıt {result.SignatureId}) ancak dosya kaydedilmedi.";
            }
        }
        catch (BackendUnavailableException ex)
        {
            // Bağlantı yoksa imza hiç atılmadı; kullanıcı yanlışlıkla "imzalandı" sanmasın.
            SignStatus.Text = "⛔ " + ex.Message;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            SignStatus.Text = "PIN hatalı veya flash bozuk.";
        }
        catch (Exception ex) { SignStatus.Text = "Belge İMZALANMADI. Hata: " + ex.Message; }
    }

    // ---- 6) Adminler (süper admin) ----
    private async void CreateAdminClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(AdminCreateStatus)) return;
        var username = AdminUsernameBox.Text.Trim();
        if (username.Length < 3) { AdminCreateStatus.Text = "Kullanıcı adı en az 3 karakter olmalı."; return; }
        var role = (AdminRoleBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "admin";
        var tempPass = string.IsNullOrWhiteSpace(AdminTempPassBox.Text) ? null : AdminTempPassBox.Text.Trim();
        try
        {
            var result = await State.Api!.CreateAdminAsync(
                AdminFullNameBox.Text.Trim(), username, AdminEmailBox.Text.Trim(), role, tempPass);
            AdminCreateStatus.Text =
                $"Yönetici oluşturuldu: {result.Username} ({result.Role}).\n" +
                $"Geçici parola: {result.TempPassword}\n" +
                "Bu parolayı kişiye elden verin; ilk girişte değiştirmesi gerekir. (Parola bir daha gösterilmez.)";
            AdminUsernameBox.Clear(); AdminFullNameBox.Clear(); AdminEmailBox.Clear(); AdminTempPassBox.Clear();
            await RefreshAdminsAsync();
        }
        catch (Exception ex) { AdminCreateStatus.Text = "Hata: " + ex.Message; }
    }

    private async void RefreshAdminsClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(AdminManageStatus)) return;
        await RefreshAdminsAsync();
    }

    private async Task RefreshAdminsAsync()
    {
        try { AdminsGrid.ItemsSource = await State.Api!.ListAdminsAsync(); AdminManageStatus.Text = ""; }
        catch (Exception ex) { AdminManageStatus.Text = "Hata: " + ex.Message; }
    }

    private async void SetAdminRoleClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(AdminManageStatus)) return;
        if (!Guid.TryParse(AdminTargetIdBox.Text.Trim(), out var id)) { AdminManageStatus.Text = "Geçerli bir yönetici kimliği girin."; return; }
        var role = (SetRoleBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "admin";
        try
        {
            await State.Api!.SetAdminRoleAsync(id, role);
            AdminManageStatus.Text = $"Rol güncellendi: {role}.";
            await RefreshAdminsAsync();
        }
        catch (Exception ex) { AdminManageStatus.Text = "Hata: " + ex.Message; }
    }

    private async void ResetAdminPasswordClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(AdminManageStatus)) return;
        if (!Guid.TryParse(AdminTargetIdBox.Text.Trim(), out var id)) { AdminManageStatus.Text = "Geçerli bir yönetici kimliği girin."; return; }
        try
        {
            var result = await State.Api!.ResetAdminPasswordAsync(id, null);
            AdminManageStatus.Text = $"Yeni geçici parola: {result.TempPassword}\nKişiye elden verin; ilk girişte değiştirmesi gerekir.";
        }
        catch (Exception ex) { AdminManageStatus.Text = "Hata: " + ex.Message; }
    }

    // ---- 7) Loglar ----
    private async void RefreshLogsClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(LogStatus)) return;
        try
        {
            var action = string.IsNullOrWhiteSpace(LogActionFilterBox.Text) ? null : LogActionFilterBox.Text.Trim();
            LogsGrid.ItemsSource = await State.Api!.ListActivityLogsAsync(action);
            LogStatus.Text = "";
        }
        catch (Exception ex) { LogStatus.Text = "Hata: " + ex.Message; }
    }

    // ---- Yardımcılar ----
    private static byte[] ExportCanvasPng(InkCanvas canvas)
    {
        var w = (int)Math.Max(1, canvas.ActualWidth);
        var h = (int)Math.Max(1, canvas.ActualHeight);
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(canvas);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    private bool RequireLogin(TextBlock status)
    {
        if (State.IsConnected) return true;
        status.Text = "Önce 1. sekmeden giriş yapın.";
        return false;
    }
}
