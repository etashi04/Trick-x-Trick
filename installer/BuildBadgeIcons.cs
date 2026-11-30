using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
public static class BuildBadgeIcons {
 public static void Build(string input,string output){
  int[] sizes={16,24,32,48,64,128,256};byte[][] frames=new byte[sizes.Length][];
  for(int k=0;k<sizes.Length;k++){
   int n=sizes[k];
   using(var ico=new Icon(input,n,n))using(var src=ico.ToBitmap())using(var bmp=new Bitmap(n,n,PixelFormat.Format32bppArgb)){
    using(var g=Graphics.FromImage(bmp)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(src,new Rectangle(0,0,n,n));
     g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
     float w=n*.43f,h=n*.29f,stroke=Math.Max(1,n*.018f),r=n*.065f;
     var box=new RectangleF(n-w-stroke/2,n-h-stroke/2,w,h);
     using(var p=new GraphicsPath()){
      p.AddArc(box.Left,box.Top,r*2,r*2,180,90);p.AddArc(box.Right-r*2,box.Top,r*2,r*2,270,90);
      p.AddArc(box.Right-r*2,box.Bottom-r*2,r*2,r*2,0,90);p.AddArc(box.Left,box.Bottom-r*2,r*2,r*2,90,90);p.CloseFigure();
      using(var fill=new SolidBrush(Color.FromArgb(7,29,73)))g.FillPath(fill,p);
      using(var pen=new Pen(Color.FromArgb(19,185,237),stroke))g.DrawPath(pen,p);
     }
     using(var f=new Font("Segoe UI",n*.20f,FontStyle.Bold,GraphicsUnit.Pixel))using(var sf=new StringFormat()){
      sf.Alignment=StringAlignment.Center;sf.LineAlignment=StringAlignment.Center;sf.FormatFlags=StringFormatFlags.NoWrap;
      g.DrawString("KR",f,Brushes.White,box,sf);
     }
    }
    using(var ms=new MemoryStream()){bmp.Save(ms,ImageFormat.Png);frames[k]=ms.ToArray();}
    if(n==256)bmp.Save(Path.ChangeExtension(output,"png"),ImageFormat.Png);
   }
  }
  using(var f=File.Create(output))using(var b=new BinaryWriter(f)){
   b.Write((ushort)0);b.Write((ushort)1);b.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;
   for(int k=0;k<sizes.Length;k++){b.Write((byte)(sizes[k]==256?0:sizes[k]));b.Write((byte)(sizes[k]==256?0:sizes[k]));b.Write((byte)0);b.Write((byte)0);b.Write((ushort)1);b.Write((ushort)32);b.Write(frames[k].Length);b.Write(offset);offset+=frames[k].Length;}
   foreach(var frame in frames)b.Write(frame);
  }
 }
}
