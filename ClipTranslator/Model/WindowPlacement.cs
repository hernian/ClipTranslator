using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace ClipTranslator.Model
{
    public enum WindowPlacementState
    {
        Normal,
        Minimized,
        Maximized
    }

    public record WindowPosition(int X, int Y);

    public record WindowRectangle(int Left, int Top, int Right, int Bottom);

    /// <summary>
    /// DevicePositionはMac環境向けなのでここではコメントアウトする
    /// 詳細は WindowHelper.WINDOWPLACEMENT構造体を参照せよ
    /// </summary>
    /// <param name="State"></param>
    /// <param name="MinPosition"></param>
    /// <param name="MaxPosition"></param>
    /// <param name="NormalPosition"></param>
    public record WindowPlacement(
        WindowPlacementState State,
        WindowPosition MinPosition,
        WindowPosition MaxPosition,
        WindowRectangle NormalPosition /*,
        WindowRectangle DevicePosition */);
}
