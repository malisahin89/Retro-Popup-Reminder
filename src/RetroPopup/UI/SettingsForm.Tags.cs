using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    private CheckedListBox _clbRemTags = null!;
    private RoundedButton _btnRemTagsManager = null!;
    private List<Guid> _remTagIds = new();

    private Control BuildEditorTagSelector()
    {
        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));

        _clbRemTags = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            CheckOnClick = true,
            IntegralHeight = false,
            Font = new Font("Segoe UI", 9f),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 8, 0),
        };
        _clbRemTags.ItemCheck += (_, e) =>
        {
            if (_loadingReminder || _extrasLoading) return;
            if (e.Index < 0 || e.Index >= _store.Tags.Count) return;
            Guid tagId = _store.Tags[e.Index].Id;
            if (e.NewValue == CheckState.Checked)
            {
                if (!_remTagIds.Contains(tagId)) _remTagIds.Add(tagId);
            }
            else
            {
                _remTagIds.Remove(tagId);
            }
            UpdatePlaceholderWarning();
            RefreshPreviewIfReminders();
        };

        _btnRemTagsManager = MakeSmallButton(Strings.Get("Btn_ManageTags"), 108);
        _btnRemTagsManager.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _btnRemTagsManager.Margin = new Padding(0, 0, 0, 0);
        _btnRemTagsManager.Click += (_, _) => OpenTagManager();

        host.Controls.Add(_clbRemTags, 0, 0);
        host.Controls.Add(_btnRemTagsManager, 1, 0);
        RefreshTagChecklist();
        return host;
    }

    private void RefreshTagChecklist()
    {
        if (_clbRemTags == null) return;
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            var valid = new HashSet<Guid>(_store.Tags.Where(t => t != null).Select(t => t.Id));
            _remTagIds = _remTagIds.Where(valid.Contains).Distinct().ToList();
            _clbRemTags.Items.Clear();
            foreach (var tag in _store.Tags)
                _clbRemTags.Items.Add(tag.Name, _remTagIds.Contains(tag.Id));
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private List<Guid> GetEditorTagIds()
    {
        if (_clbRemTags == null) return _remTagIds.Distinct().ToList();
        var result = new List<Guid>();
        for (int i = 0; i < _clbRemTags.Items.Count && i < _store.Tags.Count; i++)
        {
            if (_clbRemTags.GetItemChecked(i))
                result.Add(_store.Tags[i].Id);
        }
        return result.Distinct().ToList();
    }

    private void OpenTagManager()
    {
        using (var dialog = new TagManagerDialog(this))
        {
            dialog.ShowDialog(this);
        }
        OnStoreMutatedByDialog();
        RefreshTagChecklist();
        UpdatePlaceholderWarning();
    }

    private sealed class TagEditDialog : Form
    {
        public Tag? Result { get; private set; }

        public TagEditDialog(Tag source, bool isNew, IEnumerable<Tag>? existingTags = null)
        {
            Text = Strings.Get(isNew ? "Dialog_TagNewTitle" : "Dialog_TagEditTitle");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            ClientSize = new Size(420, 248);

            var lblName = new Label { Text = Strings.Get("Label_TagName"), Location = new Point(16, 20), Size = new Size(110, 20), ForeColor = InkColor };
            var txtName = new TextBox { Location = new Point(132, 16), Size = new Size(270, 26), Font = new Font("Segoe UI", 9.5f), Text = source.Name ?? string.Empty };
            var lblColor = new Label { Text = Strings.Get("Label_TagColor"), Location = new Point(16, 62), Size = new Size(110, 20), ForeColor = InkColor };
            var swatch = new ColorSwatch { Location = new Point(132, 56), Size = new Size(270, 30), Hex = string.IsNullOrWhiteSpace(source.Color) ? "#0078C7" : source.Color };
            var lblIcon = new Label { Text = Strings.Get("Label_TagIcon"), Location = new Point(16, 104), Size = new Size(110, 20), ForeColor = InkColor };
            var cmbIcon = new ComboBox { Location = new Point(132, 98), Size = new Size(270, 26), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9.5f) };
            cmbIcon.Items.AddRange(new object[] { "", "tag", "star", "bell", "folder", "file", "link", "clock" });
            cmbIcon.Text = source.Icon ?? string.Empty;
            var error = new Label { Location = new Point(16, 138), Size = new Size(386, 22), ForeColor = Color.FromArgb(190, 45, 45), Font = new Font("Segoe UI", 8.8f) };
            var ok = new Button { Text = Strings.Get("BtnOk"), Location = new Point(224, 198), Size = new Size(84, 32), FlatStyle = FlatStyle.System };
            var cancel = new Button { Text = Strings.Get("BtnCancel"), Location = new Point(316, 198), Size = new Size(88, 32), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };

            ok.Click += (_, _) =>
            {
                string name = txtName.Text.Trim();
                if (name.Length == 0)
                {
                    error.Text = Strings.Get("MsgBox_TagNameRequired");
                    return;
                }
                if (TagService.IsNameTaken(existingTags, name, source.Id))
                {
                    error.Text = Strings.Get("MsgBox_TagNameDuplicate");
                    return;
                }
                Result = new Tag
                {
                    Id = source.Id == Guid.Empty ? Guid.NewGuid() : source.Id,
                    Name = name,
                    Color = swatch.Hex,
                    Icon = (cmbIcon.Text ?? string.Empty).Trim(),
                };
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange(new Control[] { lblName, txtName, lblColor, swatch, lblIcon, cmbIcon, error, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    private sealed class TagManagerDialog : Form
    {
        private readonly SettingsForm _host;
        private readonly ListBox _list;
        private readonly Button _btnEdit;
        private readonly Button _btnDelete;
        private readonly List<Guid> _ids = new();

        public TagManagerDialog(SettingsForm host)
        {
            _host = host;
            Text = Strings.Get("Dialog_TagManagerTitle");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            ClientSize = new Size(460, 390);
            MinimumSize = new Size(420, 320);

            _list = new ListBox
            {
                Location = new Point(16, 16),
                Size = new Size(428, 292),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 34,
                IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            };
            _list.DrawItem += OnDrawItem;
            _list.SelectedIndexChanged += (_, _) => UpdateButtons();
            _list.DoubleClick += (_, _) => EditSelected();

            var add = new Button { Text = Strings.Get("Btn_TagAdd"), Location = new Point(16, 340), Size = new Size(94, 32), FlatStyle = FlatStyle.System, Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
            _btnEdit = new Button { Text = Strings.Get("Btn_TagEdit"), Location = new Point(116, 340), Size = new Size(94, 32), FlatStyle = FlatStyle.System, Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
            _btnDelete = new Button { Text = Strings.Get("Btn_TagDelete"), Location = new Point(216, 340), Size = new Size(94, 32), FlatStyle = FlatStyle.System, Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
            var close = new Button { Text = Strings.Get("BtnClose"), Location = new Point(344, 340), Size = new Size(100, 32), FlatStyle = FlatStyle.System, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            add.Click += (_, _) => AddTag();
            _btnEdit.Click += (_, _) => EditSelected();
            _btnDelete.Click += (_, _) => DeleteSelected();
            close.Click += (_, _) => Close();
            CancelButton = close;

            Controls.AddRange(new Control[] { _list, add, _btnEdit, _btnDelete, close });
            RefreshList(null);
        }

        private void RefreshList(Guid? selectId)
        {
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                _ids.Clear();
                foreach (var tag in _host._store.Tags)
                {
                    if (tag == null) continue;
                    _ids.Add(tag.Id);
                    _list.Items.Add(tag.Name);
                }
                int index = selectId.HasValue ? _ids.IndexOf(selectId.Value) : -1;
                if (index < 0 && _ids.Count > 0) index = 0;
                _list.SelectedIndex = index;
            }
            finally
            {
                _list.EndUpdate();
            }
            UpdateButtons();
            _list.Invalidate();
        }

        private void UpdateButtons()
        {
            int index = _list.SelectedIndex;
            bool has = index >= 0 && index < _ids.Count;
            _btnEdit.Enabled = has;
            _btnDelete.Enabled = has;
        }

        private Tag? SelectedTag()
        {
            int index = _list.SelectedIndex;
            return index >= 0 && index < _ids.Count ? TagService.Find(_host._store, _ids[index]) : null;
        }

        private void AddTag()
        {
            var draft = new Tag { Id = Guid.NewGuid(), Color = "#0078C7" };
            using var dialog = new TagEditDialog(draft, isNew: true, _host._store.Tags);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null) return;
            _host._store.Tags.Add(dialog.Result);
            RefreshList(dialog.Result.Id);
        }

        private void EditSelected()
        {
            var tag = SelectedTag();
            if (tag == null) return;
            using var dialog = new TagEditDialog(tag.Clone(), isNew: false, _host._store.Tags);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null) return;
            tag.Name = dialog.Result.Name;
            tag.Color = dialog.Result.Color;
            tag.Icon = dialog.Result.Icon;
            RefreshList(tag.Id);
        }

        private void DeleteSelected()
        {
            var tag = SelectedTag();
            if (tag == null) return;
            var answer = MessageBox.Show(this, Strings.Get("MsgBox_DeleteTagBody", tag.Name),
                Strings.Get("MsgBox_DeleteTagTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
            TagService.DeleteTag(_host._store, tag.Id);
            RefreshList(null);
        }

        private void OnDrawItem(object? sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= _host._store.Tags.Count) return;
            var tag = _host._store.Tags[e.Index];
            Color color = Rendering.PopupRenderer.ParseColor(tag.Color, Color.FromArgb(0, 120, 199));
            int cy = e.Bounds.Y + e.Bounds.Height / 2;
            using (var brush = new SolidBrush(color))
                e.Graphics.FillEllipse(brush, e.Bounds.X + 10, cy - 5, 10, 10);
            if (!string.IsNullOrWhiteSpace(tag.Icon))
            {
                using var pen = new Pen(Color.White, 1.4f);
                int cx = e.Bounds.X + 15;
                e.Graphics.DrawLine(pen, cx - 3, cy, cx + 3, cy);
                e.Graphics.DrawLine(pen, cx, cy - 3, cx, cy + 3);
            }
            Color textColor = (e.State & DrawItemState.Selected) != 0 ? SystemColors.HighlightText : InkColor;
            var textRect = new Rectangle(e.Bounds.X + 28, e.Bounds.Y, e.Bounds.Width - 36, e.Bounds.Height);
            string text = tag.Name;
            if (!string.IsNullOrWhiteSpace(tag.Icon)) text += $"  [{tag.Icon}]";
            TextRenderer.DrawText(e.Graphics, text, _list.Font, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            e.DrawFocusRectangle();
        }
    }
}
