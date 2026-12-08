
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace temdeglliin_dewter
{
    public partial class Form1 : Form
    {
        const string AppTitle = "Тэмдэглэлийн дэвтэр";
        const string VersionText = "Version 1.0";
        const string CopyrightText = "Copyright : 2026 ПХ-3 (МУБИС)";
        const string StudentName = "Оюутан: Б.Баасанжаргал";
        const string StudentCode = "Оюутны код: M.SW24S018";

        TabControl tabs = null!;
        ToolStripStatusLabel status = null!;
        ToolStripStatusLabel rowLabel = null!;
        ToolStripStatusLabel colLabel = null!;
        ToolStripStatusLabel linesLabel = null!;

        int docCount = 0;
        string lastQuery = "";
        Font editorFont = new Font("Segoe UI", 14F);

        class Doc
        {
            public TabPage Page;
            public RichTextBox Editor;
            public string Name;
            public string? Path;

            public Doc(TabPage page, RichTextBox editor, string name)
            {
                Page = page;
                Editor = editor;
                Name = name;
            }
        }

        Doc? Current => tabs.SelectedTab?.Tag as Doc;

        List<Doc> Documents =>
            tabs.TabPages.Cast<TabPage>()
            .Select(p => p.Tag)
            .OfType<Doc>()
            .ToList();

        public Form1()
        {
            InitializeComponent();

            Text = AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1000, 700);

            CreateInterface();
            CreateMenus();
            CreateToolbar();
            CreateStatus();

            tabs.SelectedIndexChanged += (s, e) => UpdateStatus();

            NewDocument();
        }

        void CreateInterface()
        {
            MenuStrip menu = new MenuStrip();
            ToolStrip toolbar = new ToolStrip();

            tabs = new TabControl
            {
                Dock = DockStyle.Fill
            };

            StatusStrip statusStrip = new StatusStrip();

            Controls.Add(tabs);
            Controls.Add(statusStrip);
            Controls.Add(toolbar);
            Controls.Add(menu);

            MainMenuStrip = menu;
        }

        ToolStripMenuItem Item(string name, Action action)
        {
            var item = new ToolStripMenuItem(name);
            item.Click += (s, e) => action();
            return item;
        }

        void CreateMenus()
        {
            var menu = MainMenuStrip!;

            var file = new ToolStripMenuItem("Файл");
            file.DropDownItems.Add(Item("Шинэ", NewDocument));
            file.DropDownItems.Add(Item("Нээх", OpenFiles));
            file.DropDownItems.Add(Item("Хадгалах", SaveCurrent));
            file.DropDownItems.Add(Item("Нэрээр хадгалах", SaveAsCurrent));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(Item("Хэвлэх", PrintCurrent));
            file.DropDownItems.Add(Item("Гарах", Close));

            var edit = new ToolStripMenuItem("Засвар");
            edit.DropDownItems.Add(Item("Буцаах", () => Edit(x => x.Undo())));
            edit.DropDownItems.Add(Item("Дахин хийх", () => Edit(x => x.Redo())));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(Item("Таслах", () => Edit(x => x.Cut())));
            edit.DropDownItems.Add(Item("Хуулах", () => Edit(x => x.Copy())));
            edit.DropDownItems.Add(Item("Буулгах", () => Edit(x => x.Paste())));
            edit.DropDownItems.Add(Item("Бүгдийг сонгох", () => Edit(x => x.SelectAll())));
            edit.DropDownItems.Add(Item("Хайх", FindText));
            edit.DropDownItems.Add(Item("Дараагийннийг хайх", FindNext));

            var view = new ToolStripMenuItem("Үзэх");
            view.DropDownItems.Add(Item("Үсгийн хэв", ChooseFont));

            var web = new ToolStripMenuItem("Вэб Апп");
            web.DropDownItems.Add(Item("Google хайлт", GoogleSearch));
            web.DropDownItems.Add(Item("Вэб хуудас нээх", OpenWebPage));

            var window = new ToolStripMenuItem("Цонх");
            window.DropDownItems.Add(Item("Дараагийн таб", () => SwitchTab(1)));
            window.DropDownItems.Add(Item("Өмнөх таб", () => SwitchTab(-1)));
            window.DropDownItems.Add(Item("Таб хаах", CloseCurrent));

            var other = new ToolStripMenuItem("Бусад");
            other.DropDownItems.Add(Item("Огноо, цаг оруулах",
                () => Edit(x => x.SelectedText = DateTime.Now.ToString("yyyy-MM-dd HH:mm"))));
            other.DropDownItems.Add(Item("Үг, тэмдэгтийн тоо", ShowCounts));
            other.DropDownItems.Add(Item("Зураг харах", ViewImage));
            other.DropDownItems.Add(Item("Том үсэг",
                () => Edit(x => x.SelectedText = x.SelectedText.ToUpper())));
            other.DropDownItems.Add(Item("Жижиг үсэг",
                () => Edit(x => x.SelectedText = x.SelectedText.ToLower())));

            var help = new ToolStripMenuItem("Тусламж");
            help.DropDownItems.Add(Item("Тухай (About)", ShowAbout));

            menu.Items.AddRange(new ToolStripItem[]
            {
                file, edit, view, web, window, other, help
            });
        }

        void CreateToolbar()
        {
            var toolbar = Controls.OfType<ToolStrip>()
                .FirstOrDefault();

            if (toolbar == null) return;

            AddButton(toolbar, "Шинэ", NewDocument);
            AddButton(toolbar, "Нээх", OpenFiles);
            AddButton(toolbar, "Хадгалах", SaveCurrent);
            toolbar.Items.Add(new ToolStripSeparator());
            AddButton(toolbar, "Хэвлэх", PrintCurrent);
            AddButton(toolbar, "Таслах", () => Edit(x => x.Cut()));
            AddButton(toolbar, "Хуулах", () => Edit(x => x.Copy()));
            AddButton(toolbar, "Буулгах", () => Edit(x => x.Paste()));
            AddButton(toolbar, "About", ShowAbout);
        }

        void AddButton(ToolStrip toolbar, string text, Action action)
        {
            var button = new ToolStripButton(text);
            button.Click += (s, e) => action();
            toolbar.Items.Add(button);
        }

        void CreateStatus()
        {
            var strip = Controls.OfType<StatusStrip>().First();

            status = new ToolStripStatusLabel("Бэлэн")
            {
                Spring = true
            };

            rowLabel = new ToolStripStatusLabel("Мөр: 1");
            colLabel = new ToolStripStatusLabel("Багана: 1");
            linesLabel = new ToolStripStatusLabel("Мөрийн тоо: 1");

            strip.Items.AddRange(new ToolStripItem[]
            {
                status, rowLabel, colLabel, linesLabel
            });
        }

        void Edit(Action<RichTextBox> action)
        {
            if (Current != null)
                action(Current.Editor);
        }

        void NewDocument()
        {
            docCount++;
            AddDocument("Тэмдэглэл" + docCount);
        }

        void AddDocument(string name, string text = "", string? path = null)
        {
            var editor = new RichTextBox
            {
                Dock = DockStyle.Fill,
                Font = editorFont,
                AcceptsTab = true,
                WordWrap = true,
                HideSelection = false
            };

            var page = new TabPage(name);
            page.Controls.Add(editor);

            var doc = new Doc(page, editor, name)
            {
                Path = path
            };

            page.Tag = doc;
            editor.Text = text;
            editor.Modified = false;

            editor.TextChanged += (s, e) =>
            {
                page.Text = doc.Name + (editor.Modified ? "*" : "");
                UpdateStatus();
            };

            editor.SelectionChanged += (s, e) => UpdateStatus();

            tabs.TabPages.Add(page);
            tabs.SelectedTab = page;
            editor.Focus();
            UpdateStatus();
        }

        void OpenFiles()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Текст файл (*.txt)|*.txt|Бүх файл (*.*)|*.*",
                Multiselect = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            foreach (string path in dialog.FileNames)
            {
                try
                {
                    AddDocument(
                        System.IO.Path.GetFileName(path),
                        File.ReadAllText(path, Encoding.UTF8),
                        path);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        bool SaveDocument(Doc doc, string path)
        {
            try
            {
                File.WriteAllText(path, doc.Editor.Text, new UTF8Encoding(false));
                doc.Path = path;
                doc.Name = System.IO.Path.GetFileName(path);
                doc.Editor.Modified = false;
                doc.Page.Text = doc.Name;
                status.Text = "Хадгалагдлаа";
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Хадгалах үед алдаа гарлаа:\n" + ex.Message);
                return false;
            }
        }

        bool Save(Doc doc)
        {
            if (!string.IsNullOrEmpty(doc.Path))
                return SaveDocument(doc, doc.Path);

            using var dialog = new SaveFileDialog
            {
                Filter = "Текст файл (*.txt)|*.txt|Бүх файл (*.*)|*.*",
                DefaultExt = "txt",
                AddExtension = true,
                FileName = doc.Name + ".txt"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return false;

            return SaveDocument(doc, dialog.FileName);
        }

        void SaveCurrent()
        {
            if (Current != null)
                Save(Current);
        }

        void SaveAsCurrent()
        {
            if (Current == null) return;

            Current.Path = null;
            Save(Current);
        }

        bool ConfirmSave(Doc doc)
        {
            if (!doc.Editor.Modified)
                return true;

            var answer = MessageBox.Show(
                doc.Name + " өөрчлөгдсөн байна. Хадгалах уу?",
                AppTitle,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (answer == DialogResult.Cancel)
                return false;

            if (answer == DialogResult.Yes)
                return Save(doc);

            return true;
        }

        void CloseCurrent()
        {
            if (Current == null) return;

            var doc = Current;

            if (!ConfirmSave(doc))
                return;

            tabs.TabPages.Remove(doc.Page);
            doc.Page.Dispose();

            if (tabs.TabPages.Count == 0)
                NewDocument();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            if (e.Cancel) return;

            foreach (var doc in Documents)
            {
                if (!ConfirmSave(doc))
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        string? Ask(string title, string label, string initial = "")
        {
            using var form = new Form
            {
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(380, 120),
                MinimizeBox = false,
                MaximizeBox = false
            };

            var textLabel = new Label
            {
                Text = label,
                Location = new Point(12, 12),
                AutoSize = true
            };

            var input = new TextBox
            {
                Text = initial,
                Location = new Point(12, 38),
                Width = 350
            };

            var ok = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(200, 75)
            };

            var cancel = new Button
            {
                Text = "Болих",
                DialogResult = DialogResult.Cancel,
                Location = new Point(285, 75)
            };

            form.Controls.AddRange(new Control[]
            {
                textLabel, input, ok, cancel
            });

            form.AcceptButton = ok;
            form.CancelButton = cancel;

            return form.ShowDialog(this) == DialogResult.OK
                ? input.Text
                : null;
        }

        void FindText()
        {
            string? query = Ask("Хайх", "Хайх үг:");

            if (string.IsNullOrWhiteSpace(query))
                return;

            lastQuery = query;
            FindNext();
        }

        void FindNext()
        {
            if (Current == null || lastQuery.Length == 0)
                return;

            var editor = Current.Editor;

            int start = editor.SelectionStart + editor.SelectionLength;

            int index = editor.Text.IndexOf(
                lastQuery,
                Math.Min(start, editor.Text.Length),
                StringComparison.CurrentCultureIgnoreCase);

            if (index < 0)
                index = editor.Text.IndexOf(
                    lastQuery,
                    StringComparison.CurrentCultureIgnoreCase);

            if (index < 0)
            {
                MessageBox.Show("Олдсонгүй");
                return;
            }

            editor.Select(index, lastQuery.Length);
            editor.Focus();
        }

        void ChooseFont()
        {
            using var dialog = new FontDialog
            {
                Font = editorFont
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            editorFont = dialog.Font;

            foreach (var doc in Documents)
                doc.Editor.Font = editorFont;
        }

        void ShowCounts()
        {
            if (Current == null) return;

            string text = Current.Editor.Text;

            int words = text.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries).Length;

            MessageBox.Show(
                "Тэмдэгт: " + text.Length +
                "\nҮг: " + words +
                "\nМөр: " + Current.Editor.Lines.Length,
                "Үг, тэмдэгтийн тоо");
        }

        void GoogleSearch()
        {
            string query = Current?.Editor.SelectedText ?? "";

            if (string.IsNullOrWhiteSpace(query))
                query = Ask("Google хайлт", "Хайх үг:") ?? "";

            if (query.Length == 0) return;

            OpenUrl("https://www.google.com/search?q=" +
                Uri.EscapeDataString(query));
        }

        void OpenWebPage()
        {
            string? url = Ask("Вэб хуудас", "URL хаяг:", "https://");

            if (!string.IsNullOrWhiteSpace(url))
                OpenUrl(url);
        }

        void OpenUrl(string url)
        {
            url = url.Trim();

            if (!url.Contains("://"))
                url = "https://" + url;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                MessageBox.Show("Зөв URL оруулна уу.");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        void PrintCurrent()
        {
            if (Current == null) return;

            string text = Current.Editor.Text;
            Font font = Current.Editor.Font;

            using var document = new PrintDocument();

            document.PrintPage += (s, e) =>
            {
                e.Graphics?.DrawString(
                    text,
                    font,
                    Brushes.Black,
                    e.MarginBounds);
            };

            using var dialog = new PrintDialog
            {
                Document = document
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
                document.Print();
        }

        void ViewImage()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Зураг|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                using var image = new Bitmap(dialog.FileName);

                using var form = new Form
                {
                    Text = System.IO.Path.GetFileName(dialog.FileName),
                    StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(800, 600)
                };

                var picture = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = new Bitmap(image)
                };

                form.Controls.Add(picture);
                form.ShowDialog(this);
                picture.Image.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        void ShowAbout()
        {
            using var form = new Form
            {
                Text = "About",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(590, 430),
                BackColor = Color.Teal
            };

            string[] information =
            {
                AppTitle,
                VersionText,
                CopyrightText,
                "All rights reserved",
                StudentName,
                StudentCode
            };

            for (int i = 0; i < information.Length; i++)
            {
                form.Controls.Add(new Label
                {
                    Text = information[i],
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 14F),
                    AutoSize = true,
                    Location = new Point(35, 30 + i * 52)
                });
            }

            var button = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(470, 380)
            };

            form.Controls.Add(button);
            form.AcceptButton = button;

            form.ShowDialog(this);
        }

        void SwitchTab(int step)
        {
            int count = tabs.TabPages.Count;

            if (count == 0) return;

            tabs.SelectedIndex =
                (tabs.SelectedIndex + step + count) % count;
        }

        void UpdateStatus()
        {
            if (Current == null) return;

            var editor = Current.Editor;

            int index = editor.SelectionStart;
            int line = editor.GetLineFromCharIndex(index);
            int column = index - editor.GetFirstCharIndexFromLine(line);

            rowLabel.Text = "Мөр: " + (line + 1);
            colLabel.Text = "Багана: " + (column + 1);
            linesLabel.Text = "Мөрийн тоо: " +
                Math.Max(1, editor.Lines.Length);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}
