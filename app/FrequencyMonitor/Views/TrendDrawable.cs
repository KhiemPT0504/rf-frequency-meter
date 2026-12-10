using Microsoft.Maui.Graphics;
namespace FrequencyMonitor.Views;
public sealed class TrendDrawable : IDrawable
{
    public double[] Values {get;set;}=Array.Empty<double>();
    public void Draw(ICanvas canvas,RectF rect)
    {
        float l=12,t=12,w=rect.Width-24,h=rect.Height-40;
        if(w<=0||h<=0)return;
        canvas.StrokeColor=Color.FromArgb("#DCE5EF"); canvas.StrokeSize=1;
        for(int i=0;i<=4;i++) canvas.DrawLine(l,t+h*i/4,l+w,t+h*i/4);
        if(Values.Length==0)return;
        var min=Values.Min(); var max=Values.Max(); var margin=Math.Max(1,(max-min)*.08); min-=margin; max+=margin;
        canvas.StrokeColor=Color.FromArgb("#0875EE");canvas.StrokeSize=2.5f;
        var path=new PathF();
        for(int i=0;i<Values.Length;i++) { float x=l+w*i/Math.Max(1,Values.Length-1); float y=t+h*(float)((max-Values[i])/(max-min)); if(i==0)path.MoveTo(x,y);else path.LineTo(x,y); }
        if(Values.Length>1)canvas.DrawPath(path);else {canvas.FillColor=Color.FromArgb("#0875EE");canvas.FillCircle(l,t+h/2,3);}
        canvas.FontColor=Color.FromArgb("#64748B");canvas.FontSize=11;canvas.DrawString($"{min:N0} – {max:N0} Hz",l,t+h+5,w,18,HorizontalAlignment.Left,VerticalAlignment.Top);
    }
}
