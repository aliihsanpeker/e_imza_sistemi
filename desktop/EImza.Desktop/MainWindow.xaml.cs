using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EImza.Core.Pki;
using EImza.Desktop.Core;
using Microsoft.Win32;

namespace EImza.Desktop;

public partial class MainWindow : Window
{
    private AppState State => AppState.Current;

    // Giriş
    private string _loginPassword = "";

    // İmzalama
    private string? _signFlashDir;
    private byte[]? _signPdf;
    private string _signPdfName = "belge.pdf";
    private SignaturePlacement _placement = new(1, 350, 700, 180, 60);
    private bool _previewDragging;
    private byte[]? _signedPdf;
    private string _signedBaseName = "belge";
    private int _signPageIndex;
    private int _signPageCount = 1;

    // Kullanıcı kaydı
    private string? _enrollVisualPath;

    // Yönetici düzenleme
    private UserResult? _editingUser;
    private UserCertificateResult? _revocableCert;

    // Sidebar
    private bool _sidebarCollapsed;
    private readonly List<(RadioButton rb, string label)> _navItems = new();

    private readonly Grid[] _views;

    public MainWindow()
    {
        InitializeComponent();

        _views = new[] { SignView, HistoryView, EnrollView, UsersView, LogsView, CaView };
        _navItems.AddRange(new[]
        {
            (NavSign, "Belge İmzala"), (NavHistory, "İmza Geçmişim"),
            (NavEnroll, "Kullanıcı Kaydı"), (NavUsers, "Kullanıcılar & Yetkiler"),
            (NavLogs, "Loglar"), (NavCa, "Sistem Kurulumu"), (NavLogin, "Yönetici Girişi"),
        });

        ApplyRoleState();
        DetectFlash();
        ShowView(SignView);
    }

    // ---------------- Navigasyon ----------------
    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender == NavSign) ShowView(SignView);
        else if (sender == NavHistory) ShowView(HistoryView);
        else if (sender == NavLogin) { LoginStatus.Text = ""; ResetPw("PasswordBox1"); ShowModal(LoginModal); }
        else if (sender == NavEnroll) ShowView(EnrollView);
        else if (sender == NavUsers) { ShowView(UsersView); _ = RefreshUsersAsync(); }
        else if (sender == NavLogs) { ShowView(LogsView); _ = RefreshLogsAsync(); }
        else if (sender == NavCa) ShowView(CaView);
    }

    private void ShowView(Grid view)
    {
        foreach (var v in _views) v.Visibility = v == view ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyRoleState()
    {
        var inn = State.IsConnected;
        var sup = State.IsSuperAdmin;

        AdminHeader.Visibility = inn ? Visibility.Visible : Visibility.Collapsed;
        NavEnroll.Visibility = inn ? Visibility.Visible : Visibility.Collapsed;          // admin + süper admin: kullanıcı kaydı
        NavUsers.Visibility = sup ? Visibility.Visible : Visibility.Collapsed;           // yetki yönetimi yalnızca süper admin
        NavLogs.Visibility = sup ? Visibility.Visible : Visibility.Collapsed;            // loglar yalnızca süper admin
        NavCa.Visibility = inn ? Visibility.Visible : Visibility.Collapsed;              // admin de kök CA'yı yükleyebilsin
        CreateCaBtn.Visibility = sup ? Visibility.Visible : Visibility.Collapsed;        // yeni CA oluşturma yalnızca süper admin
        NewAdminBtn.Visibility = sup ? Visibility.Visible : Visibility.Collapsed;

        NavLogin.Visibility = inn ? Visibility.Collapsed : Visibility.Visible;
        LoggedInBox.Visibility = inn ? Visibility.Visible : Visibility.Collapsed;
        RoleText.Text = sup ? "Süper Admin" : "Admin";
    }

    private void ToggleSidebar(object sender, RoutedEventArgs e)
    {
        _sidebarCollapsed = !_sidebarCollapsed;
        SidebarCol.Width = new GridLength(_sidebarCollapsed ? 64 : 238);
        BrandText.Visibility = _sidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
        AdminHeader.Visibility = _sidebarCollapsed ? Visibility.Collapsed
            : (State.IsConnected ? Visibility.Visible : Visibility.Collapsed);
        foreach (var (rb, label) in _navItems)
        {
            rb.Content = _sidebarCollapsed ? null : label;
            rb.ToolTip = _sidebarCollapsed ? label : null;
        }
        LoggedInBox.Visibility = _sidebarCollapsed ? Visibility.Collapsed
            : (State.IsConnected ? Visibility.Visible : Visibility.Collapsed);
    }

    // ---------------- Şifre göster/gizle ----------------
    private string PwValue(string baseName)
    {
        var eye = (ToggleButton)FindName(baseName + "Eye");
        if (eye?.IsChecked == true) return ((TextBox)FindName(baseName + "Plain")).Text;
        return ((PasswordBox)FindName(baseName)).Password;
    }

    private void TogglePw(object sender, RoutedEventArgs e)
    {
        var baseName = (string)((ToggleButton)sender).Tag;
        var pb = (PasswordBox)FindName(baseName);
        var plain = (TextBox)FindName(baseName + "Plain");
        if (((ToggleButton)sender).IsChecked == true)
        {
            plain.Text = pb.Password;
            plain.Visibility = Visibility.Visible; pb.Visibility = Visibility.Collapsed;
        }
        else
        {
            pb.Password = plain.Text;
            pb.Visibility = Visibility.Visible; plain.Visibility = Visibility.Collapsed;
        }
    }

    private void ResetPw(string baseName)
    {
        ((PasswordBox)FindName(baseName)).Clear();
        ((TextBox)FindName(baseName + "Plain")).Clear();
        var eye = (ToggleButton)FindName(baseName + "Eye");
        if (eye != null) eye.IsChecked = false;
        ((PasswordBox)FindName(baseName)).Visibility = Visibility.Visible;
        ((TextBox)FindName(baseName + "Plain")).Visibility = Visibility.Collapsed;
    }

    // ---------------- Giriş ----------------
    private async void LoginClick(object sender, RoutedEventArgs e)
    {
        try
        {
            State.Connect();
            _loginPassword = PwValue("PasswordBox1");
            var result = await State.Api!.LoginAsync(UsernameBox.Text.Trim(), _loginPassword);

            if (result.MustChangePassword)
            {
                // Ayrı bir modal adımına geç.
                ResetPw("NewPasswordBox"); ResetPw("NewPasswordBox2");
                ChangePwStatus.Text = "";
                ShowModal(ChangePwModal);
                return;
            }
            AfterLogin();
        }
        catch (Exception ex) { LoginStatus.Text = "Giriş başarısız: " + ex.Message; }
    }

    private async void ChangePasswordClick(object sender, RoutedEventArgs e)
    {
        var pw = PwValue("NewPasswordBox");
        if (pw.Length < 8) { ChangePwStatus.Text = "Yeni parola en az 8 karakter olmalı."; return; }
        if (pw != PwValue("NewPasswordBox2")) { ChangePwStatus.Text = "Parolalar eşleşmiyor."; return; }
        try
        {
            await State.Api!.ChangePasswordAsync(_loginPassword, pw);
        }
        catch (Exception ex) { ChangePwStatus.Text = "Değiştirilemedi: " + ex.Message; return; }

        // Parola değişti — yeni parolayla giriş yap.
        _loginPassword = pw;
        try
        {
            await State.Api!.LoginAsync(UsernameBox.Text.Trim(), pw);
            AfterLogin();
        }
        catch
        {
            // Değişiklik başarılı ama otomatik giriş olmadıysa kullanıcıyı giriş adımına döndür.
            ResetPw("PasswordBox1");
            ShowModal(LoginModal);
            LoginStatus.Text = "Parolanız değiştirildi. Lütfen yeni parolanızla giriş yapın.";
        }
    }

    private void AfterLogin()
    {
        HideModal();
        ApplyRoleState();
        LoginStatus.Text = "";
        PasswordBox1.Clear();
        // Rolüne göre uygun başlangıç ekranı: süper admin → yetki yönetimi, admin → kullanıcı kaydı.
        if (State.IsSuperAdmin)
        {
            NavUsers.IsChecked = true;
            ShowView(UsersView);
            _ = RefreshUsersAsync();
        }
        else
        {
            NavEnroll.IsChecked = true;
            ShowView(EnrollView);
        }
    }

    private void LogoutClick(object sender, RoutedEventArgs e)
    {
        State.Disconnect();
        ApplyRoleState();
        NavSign.IsChecked = true;
        ShowView(SignView);
    }

    private bool RequireLogin(TextBlock status)
    {
        if (State.IsConnected) return true;
        status.Text = "Önce 'Yönetici Girişi'nden giriş yapın.";
        return false;
    }

    // ---------------- Belge İmzala: flash ----------------
    private void DetectFlashClick(object sender, RoutedEventArgs e) => DetectFlash();

    private void DetectFlash()
    {
        var found = FlashLocator.Find();
        if (found is not null)
        {
            _signFlashDir = found.Directory;
            FlashStatus.Text = $"✓ {found.Directory} — {found.OwnerName}";
        }
        else
        {
            _signFlashDir = null;
            FlashStatus.Text = "Takılı harici disk bulunamadı. 'Klasör Seç' ile gösterin.";
        }
    }

    private void BrowseFlashSignClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Harici disk klasörünü seçin" };
        if (dlg.ShowDialog() != true) return;
        var info = FlashLocator.TryRead(dlg.FolderName);
        if (info is null) { FlashStatus.Text = "Seçilen klasörde geçerli bir harici disk bulunamadı."; return; }
        _signFlashDir = info.Directory;
        FlashStatus.Text = $"✓ {info.Directory} — {info.OwnerName}";
    }

    // ---------------- Belge İmzala: PDF + önizleme ----------------
    private void BrowseSignPdfClick(object sender, MouseButtonEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "PDF (*.pdf)|*.pdf" };
        if (dlg.ShowDialog() == true) LoadSignPdf(dlg.FileName);
    }

    private void PdfDrop_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        PdfDrop.BorderBrush = (Brush)FindResource("Gold");
        e.Handled = true;
    }

    private void PdfDrop_DragLeave(object sender, DragEventArgs e) => PdfDrop.BorderBrush = (Brush)FindResource("Line");

    private void PdfDrop_Drop(object sender, DragEventArgs e)
    {
        PdfDrop.BorderBrush = (Brush)FindResource("Line");
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            if (files[0].ToLowerInvariant().EndsWith(".pdf")) LoadSignPdf(files[0]);
            else PdfStatus.Text = "Yalnızca PDF dosyası.";
        }
    }

    private void LoadSignPdf(string path)
    {
        try
        {
            _signPdf = File.ReadAllBytes(path);
            _signPdfName = Path.GetFileName(path);
            _signedBaseName = Path.GetFileNameWithoutExtension(path);
            PdfStatus.Text = _signPdfName;
            try { _signPageCount = Math.Max(1, PdfStamper.GetPageCount(_signPdf)); } catch { _signPageCount = 1; }
            _signPageIndex = _signPageCount - 1; // imza genelde son sayfaya atılır: son sayfaya aç
            RenderPreview();
        }
        catch (Exception ex) { PdfStatus.Text = "Okunamadı: " + ex.Message; }
    }

    private void RenderPreview()
    {
        if (_signPdf is null) return;
        try
        {
            var img = PdfPreview.RenderPage(_signPdf, _signPageIndex);
            PreviewImage.Source = img;
            PreviewCanvas.Width = img.PixelWidth;
            PreviewCanvas.Height = img.PixelHeight;
            // İmza, o an görüntülenen sayfaya atılır.
            _placement = _placement with { PageNumber = _signPageIndex + 1 };
            SetRectFromPlacement();
            PlacementRect.Visibility = Visibility.Visible;
            PreviewPlaceholder.Visibility = Visibility.Collapsed;
            UpdatePageLabel();
        }
        catch (Exception ex) { PreviewPlaceholder.Text = "Önizleme açılamadı: " + ex.Message; PreviewPlaceholder.Visibility = Visibility.Visible; }
    }

    private void UpdatePageLabel()
    {
        PageLabel.Text = $"/ {_signPageCount}";
        PageInputBox.Text = (_signPageIndex + 1).ToString();
        PrevPageBtn.IsEnabled = _signPageIndex > 0;
        NextPageBtn.IsEnabled = _signPageIndex < _signPageCount - 1;
    }

    private void PrevPageClick(object sender, RoutedEventArgs e)
    {
        if (_signPdf is null || _signPageIndex <= 0) return;
        _signPageIndex--;
        RenderPreview();
    }

    private void NextPageClick(object sender, RoutedEventArgs e)
    {
        if (_signPdf is null || _signPageIndex >= _signPageCount - 1) return;
        _signPageIndex++;
        RenderPreview();
    }

    private void GoToPageClick(object sender, RoutedEventArgs e) => GoToTypedPage();

    private void PageInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { GoToTypedPage(); e.Handled = true; }
    }

    private void GoToTypedPage()
    {
        if (_signPdf is null) return;
        if (int.TryParse(PageInputBox.Text.Trim(), out var n))
        {
            n = Math.Max(1, Math.Min(_signPageCount, n));
            _signPageIndex = n - 1;
            RenderPreview();
        }
        else
        {
            PageInputBox.Text = (_signPageIndex + 1).ToString();
        }
    }

    private void SetRectFromPlacement()
    {
        PlacementRect.Width = _placement.Width * PdfPreview.PixelsPerPoint;
        PlacementRect.Height = _placement.Height * PdfPreview.PixelsPerPoint;
        Canvas.SetLeft(PlacementRect, _placement.X * PdfPreview.PixelsPerPoint);
        Canvas.SetTop(PlacementRect, _placement.Y * PdfPreview.PixelsPerPoint);
    }

    private void MoveRectTo(Point p)
    {
        var left = Math.Max(0, Math.Min(p.X - PlacementRect.Width / 2, PreviewCanvas.Width - PlacementRect.Width));
        var top = Math.Max(0, Math.Min(p.Y - PlacementRect.Height / 2, PreviewCanvas.Height - PlacementRect.Height));
        Canvas.SetLeft(PlacementRect, left);
        Canvas.SetTop(PlacementRect, top);
        _placement = _placement with
        {
            X = Math.Round(left * PdfPreview.PointsPerPixel),
            Y = Math.Round(top * PdfPreview.PointsPerPixel),
        };
    }

    private void PlacementMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (PreviewImage.Source is null) return;
        _previewDragging = true;
        PlacementRect.Visibility = Visibility.Visible;
        MoveRectTo(e.GetPosition(PreviewCanvas));
        PreviewCanvas.CaptureMouse();
    }

    private void PlacementMouseMove(object sender, MouseEventArgs e)
    {
        if (_previewDragging) MoveRectTo(e.GetPosition(PreviewCanvas));
    }

    private void PlacementMouseUp(object sender, MouseButtonEventArgs e)
    {
        _previewDragging = false;
        PreviewCanvas.ReleaseMouseCapture();
    }

    // ---------------- Belge İmzala: PIN + onay ----------------
    private void OpenPinModalClick(object sender, RoutedEventArgs e)
    {
        if (_signFlashDir is null) { SignStatus.Text = "Önce harici diski takın veya seçin."; return; }
        if (_signPdf is null) { SignStatus.Text = "Önce bir PDF seçin."; return; }
        PinInput.Clear();
        PinError.Text = "";
        ShowModal(PinModal);
    }

    private async void DoSignClick(object sender, RoutedEventArgs e)
    {
        var pin = PinInput.Password;
        if (pin.Length != 8 || !pin.All(char.IsDigit)) { PinError.Text = "PIN 8 haneli sayı olmalı."; return; }
        PinSignBtn.IsEnabled = false;
        try
        {
            var signing = new SigningService(AppState.NewAnonymousClient());
            var result = await signing.SignPdfAsync(_signFlashDir!, pin, _signPdf!, _placement, _signPdfName);
            _signedPdf = result.SignedPdf;
            HideModal();
            ConfirmDetail.Text = $"İmza kaydı: {result.SignatureId}\nBelgeyi kaydetmek için aşağıdan indirin.";
            ShowModal(ConfirmModal);
            SignStatus.Text = "Belge imzalandı ve sunucuya kaydedildi.";
        }
        catch (BackendUnavailableException ex) { PinError.Text = "⛔ " + ex.Message; }
        catch (System.Security.Cryptography.CryptographicException) { PinError.Text = "PIN hatalı veya flash bozuk."; }
        catch (Exception ex) { PinError.Text = "Belge İMZALANMADI. Hata: " + ex.Message; }
        finally { PinSignBtn.IsEnabled = true; }
    }

    private void SaveSignedPdfClick(object sender, RoutedEventArgs e)
    {
        if (_signedPdf is null) return;
        var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = _signedBaseName + "-imzali.pdf" };
        if (dlg.ShowDialog() == true)
        {
            File.WriteAllBytes(dlg.FileName, _signedPdf);
            SignStatus.Text = "Kaydedildi: " + dlg.FileName;
            HideModal();
        }
    }

    // ---------------- Modal yardımcıları ----------------
    private Border[] AllModals => new[] { LoginModal, ChangePwModal, PinModal, ConfirmModal, UserEditModal, RevokeCertModal, DeleteUserModal, CreateAdminModal, AdminPwModal, CaConfirmModal };

    private void ShowModal(Border card)
    {
        foreach (var c in AllModals) c.Visibility = c == card ? Visibility.Visible : Visibility.Collapsed;
        ModalHost.Visibility = Visibility.Visible;
    }

    private void HideModal()
    {
        ModalHost.Visibility = Visibility.Collapsed;
        foreach (var c in AllModals) c.Visibility = Visibility.Collapsed;
        // Giriş modalı kapanınca "Giriş" nav öğesi seçili kalmasın.
        if (!State.IsConnected && NavLogin.IsChecked == true) NavSign.IsChecked = true;
    }

    private void CloseModalClick(object sender, RoutedEventArgs e) => HideModal();

    // ---------------- İmza Geçmişim ----------------
    private void HistoryDetectClick(object sender, RoutedEventArgs e)
    {
        var found = FlashLocator.Find();
        if (found is not null) { _signFlashDir = found.Directory; HistoryStatus.Text = $"✓ {found.Directory} — {found.OwnerName}"; }
        else HistoryStatus.Text = "Takılı harici disk bulunamadı. 'Klasör Seç' ile gösterin.";
    }

    private void HistoryBrowseClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Harici disk klasörünü seçin" };
        if (dlg.ShowDialog() != true) return;
        var info = FlashLocator.TryRead(dlg.FolderName);
        if (info is null) { HistoryStatus.Text = "Seçilen klasörde geçerli bir harici disk bulunamadı."; return; }
        _signFlashDir = info.Directory; HistoryStatus.Text = $"✓ {info.Directory} — {info.OwnerName}";
    }

    private async void LoadMyHistoryClick(object sender, RoutedEventArgs e)
    {
        var dir = _signFlashDir;
        if (dir is null) { DetectFlash(); dir = _signFlashDir; }
        if (dir is null) { HistoryStatus.Text = "Harici disk bulunamadı. Tarayın veya klasör seçin."; return; }
        try
        {
            var certId = SigningService.ReadCertificateId(dir);
            MyHistoryGrid.ItemsSource = await AppState.NewAnonymousClient().ListMySignaturesAsync(certId);
            HistoryStatus.Text = "";
        }
        catch (Exception ex) { HistoryStatus.Text = "Hata: " + ex.Message; }
    }

    // ---------------- Kullanıcı Kaydı ----------------
    private void ClearCanvasClick(object sender, RoutedEventArgs e) => SignatureCanvas.Strokes.Clear();

    private void BrowseVisualClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Görsel (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
        if (dlg.ShowDialog() == true) { _enrollVisualPath = dlg.FileName; VisualPathBox.Text = Path.GetFileName(dlg.FileName); }
    }

    private void BrowseFlashClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Harici disk klasörünü seçin" };
        if (dlg.ShowDialog() == true) FlashPathBox.Text = dlg.FolderName;
    }

    private async void EnrollClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(EnrollStatus)) return;
        if (State.RootCa is null) { EnrollStatus.Text = "Önce 'Sistem Kurulumu'ndan kök CA oluşturun/yükleyin."; return; }

        var pin = PinBox.Password;
        if (pin.Length != 8 || !pin.All(char.IsDigit)) { EnrollStatus.Text = "PIN 8 haneli sayı olmalı."; return; }
        if (!int.TryParse(ValidityBox.Text.Trim(), out var years) || years <= 0) { EnrollStatus.Text = "Geçerlilik yılı geçersiz."; return; }
        if (string.IsNullOrWhiteSpace(FlashPathBox.Text)) { EnrollStatus.Text = "Harici disk klasörü seçin."; return; }

        try
        {
            byte[] visual;
            if (SignatureCanvas.Strokes.Count > 0) visual = ExportCanvasPng(SignatureCanvas);
            else if (!string.IsNullOrWhiteSpace(_enrollVisualPath) && File.Exists(_enrollVisualPath)) visual = await File.ReadAllBytesAsync(_enrollVisualPath);
            else visual = [];

            var req = new EnrollmentRequest(FullNameBox.Text.Trim(), IdentifierBox.Text.Trim(), EmailBox.Text.Trim(),
                pin, years, visual, FlashPathBox.Text.Trim());
            var result = await State.Enroll!.EnrollUserAsync(State.RootCa, req);
            EnrollStatus.Text = $"Tamam. Kullanıcı ve sertifika oluşturuldu; flash '{EImza.Core.Flash.FlashStore.FolderName}' alt klasörüne yazıldı.\nuserId: {result.UserId}";
        }
        catch (Exception ex) { EnrollStatus.Text = "Hata: " + ex.Message; }
    }

    // ---------------- Kullanıcılar & Yetkiler ----------------
    private async void RefreshUsersClick(object sender, RoutedEventArgs e) => await RefreshUsersAsync();

    private async Task RefreshUsersAsync()
    {
        if (!State.IsConnected) return;
        try { UsersGrid.ItemsSource = await State.Api!.ListUsersAsync(); UsersStatus.Text = ""; }
        catch (Exception ex) { UsersStatus.Text = "Hata: " + ex.Message; }
    }

    private async void UsersGrid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (UsersGrid.SelectedItem is UserResult u) await OpenUserEditAsync(u);
    }

    private async void EditSelectedUserClick(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is UserResult u) await OpenUserEditAsync(u);
        else UsersStatus.Text = "Önce listeden bir kullanıcı seçin.";
    }

    private async Task OpenUserEditAsync(UserResult u)
    {
        _editingUser = u;
        _revocableCert = null;

        EditUserInitial.Text = Initials(u.FullName);
        EditUserTitle.Text = u.FullName;
        EditUserName.Text = $"Kimlik: {u.Identifier}  ·  {RoleLabel(u.Role)}  ·  {(u.Status == "active" ? "Aktif" : "Pasif")}";
        EditRoleBox.SelectedIndex = u.Role switch { "signer" => 0, "admin" => 1, "super_admin" => 2, _ => 0 };
        ToggleStatusBtn.Content = u.Status == "active" ? "Pasifleştir" : "Aktifleştir";
        EditUserStatus.Text = "";

        // Tehlikeli işlemler (iptal/sil) yalnızca süper admin içindir.
        DangerZone.Visibility = State.IsSuperAdmin ? Visibility.Visible : Visibility.Collapsed;
        ShowModal(UserEditModal);

        if (State.IsSuperAdmin)
            await LoadUserCertInfoAsync(u);
    }

    private async Task LoadUserCertInfoAsync(UserResult u)
    {
        RevokeCertBtn.IsEnabled = false;
        EditCertInfo.Text = "Sertifika bilgisi yükleniyor…";
        try
        {
            var certs = await State.Api!.ListUserCertificatesAsync(u.Id);
            if (certs.Count == 0)
            {
                EditCertInfo.Text = "Bu kullanıcının sertifikası yok (iptal edilecek bir şey yok).";
                return;
            }

            _revocableCert = certs.FirstOrDefault(c => c.Status == "valid");
            var shortId = certs[0].Id.ToString()[..8];
            if (_revocableCert is not null)
            {
                EditCertInfo.Text = $"Geçerli sertifika: {_revocableCert.SerialNumber} (kimlik {_revocableCert.Id.ToString()[..8]}…). İptal edilebilir.";
                RevokeCertBtn.IsEnabled = true;
            }
            else
            {
                EditCertInfo.Text = $"Sertifika mevcut ancak zaten iptal edilmiş ({certs[0].SerialNumber}).";
            }
        }
        catch (Exception ex) { EditCertInfo.Text = "Sertifika bilgisi alınamadı: " + ex.Message; }
    }

    private static string Initials(string? name)
    {
        var n = name?.Trim();
        if (string.IsNullOrEmpty(n)) return "?";
        var parts = n.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return (parts.Length == 1 ? parts[0][..1] : $"{parts[0][0]}{parts[^1][0]}").ToUpperInvariant();
    }

    private static string RoleLabel(string role) => role switch
    {
        "super_admin" => "Süper Admin",
        "admin" => "Admin",
        _ => "İmzacı",
    };

    private async void SaveRoleClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null) return;
        var role = (EditRoleBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "signer";
        try
        {
            await State.Api!.SetAdminRoleAsync(_editingUser.Id, role);
            EditUserStatus.Text = $"Rol güncellendi: {role}.";
            await RefreshUsersAsync();
        }
        catch (Exception ex) { EditUserStatus.Text = "Hata: " + ex.Message; }
    }

    private async void ToggleUserStatusClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null) return;
        var newStatus = _editingUser.Status == "active" ? "passive" : "active";
        try
        {
            await State.Api!.SetUserStatusAsync(_editingUser.Id, newStatus);
            EditUserStatus.Text = $"Durum: {newStatus}.";
            ToggleStatusBtn.Content = newStatus == "active" ? "Pasifleştir" : "Aktifleştir";
            await RefreshUsersAsync();
        }
        catch (Exception ex) { EditUserStatus.Text = "Hata: " + ex.Message; }
    }

    private void OpenCreateAdminClick(object sender, RoutedEventArgs e)
    {
        if (!State.IsSuperAdmin) { UsersStatus.Text = "Yeni yönetici yalnızca süper admin tarafından oluşturulur."; return; }
        NewAdminFullName.Clear(); NewAdminIdentifier.Clear(); NewAdminEmail.Clear(); NewAdminUsername.Clear();
        NewAdminRole.SelectedIndex = 0; CreateAdminStatus.Text = "";
        ShowModal(CreateAdminModal);
    }

    private async void CreateAdminClick(object sender, RoutedEventArgs e)
    {
        var username = NewAdminUsername.Text.Trim();
        if (username.Length < 3) { CreateAdminStatus.Foreground = (Brush)FindResource("Bad"); CreateAdminStatus.Text = "Kullanıcı adı en az 3 karakter."; return; }
        var role = (NewAdminRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "admin";
        try
        {
            var r = await State.Api!.CreateAdminAsync(NewAdminFullName.Text.Trim(), username,
                NewAdminIdentifier.Text.Trim(), NewAdminEmail.Text.Trim(), role, null);
            await RefreshUsersAsync();
            // Oluşturma modalını kapat, geçici parolayı ayrı ve kopyalanabilir modalda göster.
            AdminPwInfo.Text = $"{r.Username} ({r.Role}) oluşturuldu. Geçici parolayı kişiye elden verin; ilk girişte değiştirir.";
            GeneratedPwBox.Text = r.TempPassword;
            AdminPwCopyStatus.Text = "";
            ShowModal(AdminPwModal);
        }
        catch (Exception ex) { CreateAdminStatus.Foreground = (Brush)FindResource("Bad"); CreateAdminStatus.Text = "Hata: " + ex.Message; }
    }

    private void CopyAdminPwClick(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(GeneratedPwBox.Text); AdminPwCopyStatus.Text = "✓ Panoya kopyalandı."; }
        catch (Exception ex) { AdminPwCopyStatus.Text = "Kopyalanamadı: " + ex.Message; }
    }

    // Onay modallarından "Vazgeç": kullanıcı yönet moduna geri dön.
    private void BackToUserEditClick(object sender, RoutedEventArgs e) => ShowModal(UserEditModal);

    // ---- Sertifika iptal (kullanıcı modalinden) ----
    private void OpenRevokeCertModalClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null || _revocableCert is null) return;
        RevokeModalInfo.Text = $"\"{_editingUser.FullName}\" kullanıcısının sertifikası ({_revocableCert.SerialNumber}) iptal edilecek. " +
                               "İptal sonrası bu sertifikayla atılmış tüm imzalar doğrulamada 'geçersiz' döner. Kullanıcı listede kalır.";
        RevokeReasonInput.Text = "";
        RevokeModalStatus.Text = "";
        ShowModal(RevokeCertModal);
    }

    private async void ConfirmRevokeCertClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null || _revocableCert is null) return;
        var reason = RevokeReasonInput.Text.Trim();
        if (reason.Length == 0) { RevokeModalStatus.Text = "Lütfen bir iptal sebebi girin."; return; }
        ConfirmRevokeBtn.IsEnabled = false;
        try
        {
            await State.Api!.RevokeCertificateAsync(_revocableCert.Id, reason);
            await RefreshUsersAsync();
            HideModal();
            UsersStatus.Text = $"\"{_editingUser.FullName}\" kullanıcısının sertifikası iptal edildi.";
        }
        catch (Exception ex) { RevokeModalStatus.Text = "Hata: " + ex.Message; }
        finally { ConfirmRevokeBtn.IsEnabled = true; }
    }

    // ---- Kullanıcı silme (kullanıcı modalinden) ----
    private void OpenDeleteUserModalClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null) return;
        DeleteModalInfo.Text = $"\"{_editingUser.FullName}\" ({RoleLabel(_editingUser.Role)}, kimlik {_editingUser.Identifier}) kalıcı olarak silinecek.";
        DeleteReasonInput.Text = "";
        DeleteModalStatus.Text = "";
        ShowModal(DeleteUserModal);
    }

    private async void ConfirmDeleteUserClick(object sender, RoutedEventArgs e)
    {
        if (_editingUser is null) return;
        var reason = DeleteReasonInput.Text.Trim();
        if (reason.Length == 0) { DeleteModalStatus.Text = "Lütfen bir silme sebebi girin."; return; }
        ConfirmDeleteBtn.IsEnabled = false;
        try
        {
            var name = _editingUser.FullName;
            await State.Api!.DeleteUserAsync(_editingUser.Id, reason);
            await RefreshUsersAsync();
            HideModal();
            UsersStatus.Text = $"\"{name}\" kullanıcısı silindi.";
        }
        catch (Exception ex) { DeleteModalStatus.Text = "Hata: " + ex.Message; }
        finally { ConfirmDeleteBtn.IsEnabled = true; }
    }

    // ---------------- Loglar ----------------
    private async void RefreshLogsClick(object sender, RoutedEventArgs e) => await RefreshLogsAsync();

    private async Task RefreshLogsAsync()
    {
        if (!RequireLogin(LogStatus)) return;
        try
        {
            var action = string.IsNullOrWhiteSpace(LogActionFilterBox.Text) ? null : LogActionFilterBox.Text.Trim();
            var logs = await State.Api!.ListActivityLogsAsync(action);
            LogsGrid.ItemsSource = logs;
            LogStatus.Text = logs.Count == 0 ? "Kayıt bulunamadı." : $"{logs.Count} kayıt.";
        }
        catch (Exception ex) { LogStatus.Text = "Hata: " + ex.Message; }
    }

    // ---------------- Sistem Kurulumu (Kök CA) ----------------
    private void BrowsePfxClick(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "PFX (*.pfx)|*.pfx", FileName = "root-ca.pfx", OverwritePrompt = false, CheckFileExists = false };
        if (dlg.ShowDialog() == true) PfxPathBox.Text = dlg.FileName;
    }

    // Her iki CA işlemi de önce bir onay modalı gösterir; onaylanınca ilgili iş yürür.
    private Func<Task>? _caConfirmAction;

    private void CreateCaClick(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin(CaStatus)) return;
        if (!State.IsSuperAdmin) { CaStatus.Text = "Yeni kök CA yalnızca süper admin tarafından oluşturulur."; return; }
        CaConfirmTitle.Text = "Yeni kök CA oluşturulsun mu?";
        CaConfirmText.Text = "DİKKAT: Yeni bir kök CA oluşturmak mevcut aktif CA'yı emekliye ayırır ve daha önce üretilmiş tüm sertifikalar 'geçersiz' duruma düşer. Yalnızca ilk kurulumda veya kasıtlı yenilemede kullanın.";
        _caConfirmAction = DoCreateCaAsync;
        ShowModal(CaConfirmModal);
    }

    private void LoadCaClick(object sender, RoutedEventArgs e)
    {
        CaConfirmTitle.Text = "Mevcut kök CA yüklensin mi?";
        CaConfirmText.Text = "Seçilen PFX dosyası bu oturumda kök CA olarak yüklenip kullanıcı kaydında kullanılacak. Sunucudaki kayıt değişmez.";
        _caConfirmAction = DoLoadCaAsync;
        ShowModal(CaConfirmModal);
    }

    private async void CaConfirmYesClick(object sender, RoutedEventArgs e)
    {
        var action = _caConfirmAction;
        _caConfirmAction = null;
        HideModal();
        if (action is not null) await action();
    }

    private async Task DoCreateCaAsync()
    {
        try
        {
            State.RootCa = await State.Enroll!.CreateAndRegisterRootCaAsync(CaNameBox.Text.Trim(), PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Kök CA oluşturuldu, PFX kaydedildi ve açık sertifikası sunucuya kaydedildi.";
        }
        catch (Exception ex) { CaStatus.Text = "Hata: " + ex.Message; }
    }

    private Task DoLoadCaAsync()
    {
        try
        {
            State.RootCa = RootCaStore.Load(PfxPathBox.Text.Trim(), CaPasswordBox.Password);
            CaStatus.Text = "Mevcut kök CA yüklendi.";
        }
        catch (Exception ex) { CaStatus.Text = "Yüklenemedi: " + ex.Message; }
        return Task.CompletedTask;
    }

    // ---------------- Yardımcılar ----------------
    private static byte[] ExportCanvasPng(InkCanvas canvas)
    {
        var strokes = canvas.Strokes;
        if (strokes.Count == 0) return [];

        // Yalnızca çizimin kapladığı alanı al (boş beyaz kenar bırakma).
        var b = strokes.GetBounds();
        if (b.IsEmpty || b.Width < 1 || b.Height < 1) return [];

        const double scale = 4.0; // yüksek çözünürlük → keskin, pürüzsüz imza
        const double pad = 8.0;   // mürekkep çevresinde küçük boşluk (DIP)
        var pxW = (int)Math.Ceiling((b.Width + pad * 2) * scale);
        var pxH = (int)Math.Ceiling((b.Height + pad * 2) * scale);

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushTransform(new TranslateTransform(-b.X + pad, -b.Y + pad));
            strokes.Draw(dc); // zemin çizilmez → PNG şeffaf kalır, yalnızca mürekkep görünür
            dc.Pop();
            dc.Pop();
        }

        var rtb = new RenderTargetBitmap(pxW, pxH, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }
}
