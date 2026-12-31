using System.Drawing;

namespace WindowResizer.Application.Ports
{
    internal interface IWindowIconSource
    {
        Image ForFile(string executablePath);
        Image ForFileName(string fileName);
        void Clear();
    }
}
