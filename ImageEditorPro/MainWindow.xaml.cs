using System.Drawing;
using System.IO;
using System.Linq.Expressions;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ImageEditorPro
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private BitmapSource originalImage;
        private WriteableBitmap currentImage;
        public MainWindow()
        {
            InitializeComponent();
        }
        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var open = new Microsoft.Win32.OpenFileDialog();
            open.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";

            if (open.ShowDialog() == true && !string.IsNullOrEmpty(open.FileName))
            {
                try
                {
                    originalImage = new BitmapImage(new Uri(open.FileName));
                    Prewiew.Source = originalImage;
                    currentImage = ConvertToWritableBitmap(originalImage);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось загрузить изображение");

                }
            }
            
        }
        private void ApplyButton_Click(Object sender, RoutedEventArgs e)
        {
            if (originalImage == null) return;

            var scaledImage = ResizeImage(originalImage, SizeSlider.Value);

            currentImage = ConvertToWritableBitmap(scaledImage);

            ApplyImageEffects(currentImage, ContrastSlider.Value, SaturationSlider.Value, (int)BrightnessSlider.Value);

            Prewiew.Source = currentImage;
        }
        private void SaveImage_Click(object sender, RoutedEventArgs e)
        {
            if (currentImage == null) return;

            var save = new Microsoft.Win32.SaveFileDialog();
            save.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";
            save.DefaultExt = ".png";

            if (save.ShowDialog() == true)
            {
                SaveBitmapToFile(currentImage, save.FileName);
            }
        }
        private BitmapSource ResizeImage(BitmapSource source, double scale)
        {
            var transform = new ScaleTransform(scale, scale);
            var transformed = new TransformedBitmap(source, transform);
            return transformed;
        }
        private WriteableBitmap ConvertToWritableBitmap(BitmapSource bitmapSource)
        {
            var writeableBitmap = new WriteableBitmap(
                bitmapSource.PixelWidth, bitmapSource.PixelHeight, bitmapSource.DpiX, bitmapSource.DpiY, bitmapSource.Format, null);

            writeableBitmap.Lock();
            bitmapSource.CopyPixels(
                Int32Rect.Empty,
                writeableBitmap.BackBuffer,
                writeableBitmap.BackBufferStride * writeableBitmap.PixelHeight,
                writeableBitmap.BackBufferStride);
            writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, writeableBitmap.PixelWidth, writeableBitmap.PixelHeight));
            writeableBitmap.Unlock();

            return writeableBitmap;
        }

        private void SaveBitmapToFile(WriteableBitmap bitmap, string filename)
        {
            BitmapEncoder encoder;

            string ext = System.IO.Path.GetExtension(filename).ToLower();
            if (ext == ".png")
                encoder = new PngBitmapEncoder();
            else
                encoder = new JpegBitmapEncoder();

            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (var fileStream = new FileStream(filename, FileMode.Create))
            {
                encoder.Save(fileStream);
            }
        }

        private void ApplyImageEffects(WriteableBitmap bitmap, double contrast, double saturation, int brightness)
        {
            bitmap.Lock();

            try
            {
                int pixelCount = bitmap.PixelWidth * bitmap.PixelHeight;
                int bytesPerPixel = (bitmap.Format.BitsPerPixel + 7) / 8; 
                byte[] pixels = new byte[pixelCount * bytesPerPixel];
                bitmap.CopyPixels(pixels, bitmap.BackBufferStride, 0);

                for (int i = 0; i < pixels.Length; i += bytesPerPixel)
                {
                    byte b = pixels[i];
                    byte g = pixels[i + 1];
                    byte r = pixels[i + 2];
                    r = ApplyContrast(r, contrast);
                    g = ApplyContrast(g, contrast);
                    b = ApplyContrast(b, contrast);

                    ApplySaturation(ref r, ref g, ref b, saturation);

                    r = ApplyBrightness(r, brightness);
                    g = ApplyBrightness(g, brightness);
                    b = ApplyBrightness(b, brightness);

                    pixels[i] = b;
                    pixels[i + 1] = g;
                    pixels[i + 2] = r;
                }
                bitmap.WritePixels(
                    new Int32Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight),
                    pixels,
                    bitmap.BackBufferStride,
                    0);
            }
            finally
            {
                bitmap.Unlock();
            }
        }

        private byte ApplyContrast(byte color, double contrast)
        {
            double result = (color - 128) * contrast + 128;
            return (byte)Clamp(result, 0, 255);
        }

        private void ApplySaturation(ref byte r, ref byte g, ref byte b, double saturation)
        {
            double gray = 0.3 * r + 0.59 * g + 0.11 * b;
            r = (byte)Clamp(gray + (r - gray) * saturation, 0, 255);
            g = (byte)Clamp(gray + (g - gray) * saturation, 0, 255);
            b = (byte)Clamp(gray + (b - gray) * saturation, 0, 255);
        }
        private byte ApplyBrightness(byte color, int brightness)
        {
            double result = color + brightness;
            return (byte)Clamp(result, 0, 255);
        }

        private double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}