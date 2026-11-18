import { Routes, Route, useLocation } from "react-router-dom";
import { useEffect } from "react";
import Navbar from "./components/Navbar";
import Footer from "./components/Footer";
import HomePage from "./components/HomePage";
import VerifyPage from "./components/VerifyPage";
import DownloadPage from "./components/DownloadPage";
import HowToPage from "./components/HowToPage";
import ContactPage from "./components/ContactPage";
import AboutPage from "./components/AboutPage";

function ScrollToTop() {
  const { pathname } = useLocation();
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);
  return null;
}

export default function App() {
  return (
    <>
      <ScrollToTop />
      <Navbar />
      <main>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/dogrula" element={<VerifyPage />} />
          <Route path="/indir" element={<DownloadPage />} />
          <Route path="/nasil-kullanilir" element={<HowToPage />} />
          <Route path="/iletisim" element={<ContactPage />} />
          <Route path="/hakkimizda" element={<AboutPage />} />
          <Route path="*" element={<HomePage />} />
        </Routes>
      </main>
      <Footer />
    </>
  );
}
