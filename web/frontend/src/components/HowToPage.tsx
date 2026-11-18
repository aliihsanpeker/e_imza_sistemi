import type { ReactNode } from "react";
import { Link } from "react-router-dom";

type Card = { t: string; body: ReactNode };

const VERIFY_STEPS: Card[] = [
  {
    t: "PDF belgenizi hazırlayın",
    body: (
      <>
        <p>Doğrulamak istediğiniz <strong>imzalı PDF</strong> belgesini bilgisayarınıza alın. Belge bir e-posta ekinden, bir paylaşım bağlantısından ya da arşivinizden gelebilir.</p>
        <p>Dosyayı açıp değiştirmenize gerek yoktur; doğrulama yalnızca dosyanın kendisi üzerinden yapılır.</p>
      </>
    ),
  },
  {
    t: "Doğrula sayfasını açın",
    body: (
      <>
        <p><strong>Belge Doğrula</strong> sayfasına gidin. Buraya ulaşmak için hesap açmanıza ya da giriş yapmanıza gerek yoktur; sayfa herkese açıktır.</p>
        <p>PDF’i gri alana <strong>sürükleyip bırakın</strong> veya alana tıklayıp dosya seçiciden belgenizi seçin.</p>
      </>
    ),
  },
  {
    t: "Belgeyi yükleyin",
    body: (
      <>
        <p>“Belgeyi Doğrula” düğmesine basın. Tarayıcınız dosyanın <strong>özetini (hash)</strong> hesaplar ve sistemdeki kayıtla karşılaştırır.</p>
        <p>Belgenizin içeriği sunucuda saklanmaz; yalnızca parmak izi niteliğindeki özeti kontrol için kullanılır.</p>
      </>
    ),
  },
  {
    t: "Sonucu yorumlayın",
    body: (
      <>
        <p><strong>Geçerli:</strong> belge orijinaldir ve imzadan sonra değişmemiştir. İmzalayan ve imza tarihi görüntülenir.</p>
        <p><strong>Geçersiz:</strong> sertifika iptal edilmiş veya imza tutmuyordur. <strong>Bulunamadı:</strong> belge kayıtlı değildir ya da imzadan sonra değiştirilmiştir.</p>
      </>
    ),
  },
];

const SIGN_STEPS: Card[] = [
  {
    t: "Uygulamayı indirin ve kurun",
    body: (
      <>
        <p><strong>İndir</strong> sayfasından Windows masaüstü imza uygulamasını indirin ve bilgisayarınıza kurun.</p>
        <p>İmzalama bu uygulama üzerinden, kendi cihazınızda yapılır; internet bağlantısı gerektirmez.</p>
      </>
    ),
  },
  {
    t: "Harici diskinizi takın",
    body: (
      <>
        <p>Birim yöneticinizin sizin için hazırladığı <strong>harici diski (flash)</strong> bilgisayarınıza takın.</p>
        <p>Özel anahtarınız bu diskte <strong>şifreli</strong> olarak durur ve hiçbir zaman sunucuya gönderilmez.</p>
      </>
    ),
  },
  {
    t: "PIN’inizi girin",
    body: (
      <>
        <p>Uygulama sizden <strong>8 haneli PIN’inizi</strong> ister. PIN, diskteki anahtarınızı yalnızca sizin kullanabilmeniz için bir güvenlik katmanıdır.</p>
        <p>PIN’inizi kimseyle paylaşmayın; disk kaybolursa birim yöneticinize bildirin, sertifikanız iptal edilir.</p>
      </>
    ),
  },
  {
    t: "Belgeyi imzalayın",
    body: (
      <>
        <p>İmzalamak istediğiniz <strong>PDF’i seçin</strong>, dilerseniz imza görünümünün yerini belirleyin ve imzalayın.</p>
        <p>İmza tamamlandığında doğrulama kaydı sunucuya düşer; belgenin özeti ve imza bilgileri saklanır.</p>
      </>
    ),
  },
  {
    t: "İmzalı belgeyi paylaşın",
    body: (
      <>
        <p>İmzalı PDF’i e-posta, paylaşım bağlantısı ya da yazıcı çıktısı olarak dilediğiniz gibi paylaşabilirsiniz.</p>
        <p>Belgeyi alan <strong>herkes</strong>, bu sitedeki Belge Doğrula sayfasından gerçekliğini saniyeler içinde kontrol edebilir.</p>
      </>
    ),
  },
];

function HowToCards({ steps }: { steps: Card[] }) {
  return (
    <div className="howto-cards">
      {steps.map((s, i) => (
        <article className={`howto-card ${i % 2 === 0 ? "navy" : "gold"}`} key={s.t}>
          <div className="hc-head">
            <span className="hc-no">{i + 1}</span>
            <h3>{s.t}</h3>
          </div>
          <div className="hc-body">{s.body}</div>
        </article>
      ))}
    </div>
  );
}

export default function HowToPage() {
  return (
    <div className="container page">
      <header className="page-head">
        <h1 className="rule-gold">Nasıl Kullanılır</h1>
        <p>
          Sistem iki iş yapar: <strong>belge doğrulama</strong> herkese açıktır ve hesap
          gerektirmez; <strong>belge imzalama</strong> ise size verilen flash ve PIN ile
          masaüstü uygulamasında yapılır. Aşağıda her iki akışı adım adım bulabilirsiniz.
        </p>
      </header>

      <section className="howto-section">
        <h2 style={{ marginBottom: 4 }}>Belge doğrulama</h2>
        <p className="howto-lead">
          İmzalı bir belgenin gerçek olup olmadığını herkes, hesap açmadan kontrol edebilir.
        </p>
        <HowToCards steps={VERIFY_STEPS} />
      </section>

      <section className="howto-section">
        <h2 style={{ marginBottom: 4 }}>Belge imzalama</h2>
        <p className="howto-lead">
          İmzalama, yalnızca size verilen harici disk ve PIN ile masaüstü uygulamasında yapılır.
        </p>
        <HowToCards steps={SIGN_STEPS} />
      </section>

      <div style={{ marginTop: 8, display: "flex", gap: 12, flexWrap: "wrap" }}>
        <Link to="/dogrula" className="btn btn-primary">Belge Doğrula</Link>
        <Link to="/indir" className="btn btn-ghost">Uygulamayı İndir</Link>
      </div>
    </div>
  );
}
