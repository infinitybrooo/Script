from pathlib import Path
p=Path('tools/IconBuilder/Program.cs');s=p.read_text(encoding='utf-8-sig');a=s.index('                dc.DrawRoundedRectangle(');b=s.index('dc.Pop();',a)+len('dc.Pop();');s=s[:a]+'''                dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(22,35,62),Color.FromRgb(57,32,91),45),new Pen(new SolidColorBrush(Color.FromRgb(115,95,163)),3),new Rect(3,3,250,250),54,54);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(45,117,221,233)),null,new Point(191,62),46,46);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(70,0,0,0)),null,new Rect(56,42,143,185),18,18);
                dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(244,240,255),Color.FromRgb(200,219,245),90),null,new Rect(47,30,143,185),18,18);
                var line=new Pen(new SolidColorBrush(Color.FromRgb(105,105,147)),9){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                dc.DrawLine(line,new Point(76,73),new Point(159,73));dc.DrawLine(line,new Point(76,103),new Point(145,103));dc.DrawLine(line,new Point(76,133),new Point(119,133));
                dc.DrawGeometry(new LinearGradientBrush(Color.FromRgb(173,134,255),Color.FromRgb(102,208,232),45),new Pen(new SolidColorBrush(Color.FromRgb(38,38,66)),4),Geometry.Parse("M 105,181 L 117,151 L 194,74 Q 208,62 220,76 Q 228,88 216,100 L 139,177 Z"));
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(49,41,78)),null,Geometry.Parse("M 105,181 L 117,151 L 139,177 Z"));
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(248,239,255)),5),new Point(130,152),new Point(202,81));
                dc.Pop();''' +s[b:];p.write_text(s,encoding='utf-8')
p=Path('app/App.xaml');s=p.read_text(encoding='utf-8-sig');palette={'#F1EAF8':'#EDF2FA','#B6A8C7':'#ADBBD3','#C7A4FF':'#C3B1FF','#211C2B':'#192233','#2B2437':'#263248','#493C59':'#3B4B65','#40314F':'#354561','#25212B':'#1C2738','#18141F':'#111925'}
for old,new in palette.items():s=s.replace(old,new)
p.write_text(s,encoding='utf-8')
p=Path('app/MainWindow.xaml');s=p.read_text(encoding='utf-8-sig');
for old,new in palette.items():s=s.replace(old,new)
s=s.replace('PRUEBA TÉCNICA 0.4','ESTUDIO DE GUION · 0.5').replace('Width="205"','Width="220"').replace('Width="280"','Width="300"');a=s.index('<TextBlock Text="&gt;_"');b=s.index('/>',a)+2;s=s[:a]+'<Image Source="Assets/cheatguys-script.ico" Width="36" Height="36"/>'+s[b:];s=s.replace('Borrador · El autor conserva la aprobación narrativa','Tu historia, escena por escena.');p.write_text(s,encoding='utf-8')
p=Path('app/HomeWindow.cs');s=p.read_text(encoding='utf-8-sig').replace('Tu próxima escena empieza aquí.','Un espacio para tus historias.').replace('CHEATGUYS SCRIPT / ESTUDIO','CHEATGUYS SCRIPT / ESTUDIO CREATIVO');p.write_text(s,encoding='utf-8')
p=Path('app/CheatGuys.Script.csproj');s=p.read_text(encoding='utf-8-sig').replace('<Version>0.4.0</Version>','<Version>0.5.0</Version>');p.write_text(s,encoding='utf-8')
