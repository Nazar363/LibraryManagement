// =====================================================================
// Веб-інтерфейс до LibraryManagement.Api.
// Звичайний JavaScript без бібліотек. Усі запити йдуть на той самий
// сервер (відносні адреси /api/...), тому налаштовувати CORS не треба.
// =====================================================================

// ---------- Допоміжні функції ----------

// Створює HTML-елемент. Рядки в children додаються як текст (не як HTML),
// тому дані з бази не можуть вставити в сторінку чужий код.
function h(tag, props = {}, children = []) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(props)) {
    if (value === undefined || value === null || value === false) continue;
    if (key === 'class') node.className = value;
    else if (key.startsWith('on')) node.addEventListener(key.slice(2), value);
    else node.setAttribute(key, value === true ? '' : value);
  }
  for (const child of [].concat(children)) {
    if (child !== null && child !== undefined) node.append(child);
  }
  return node;
}

const STATUS_TEXT = {
  Available: 'Вільний',
  Borrowed: 'Видано',
  Lost: 'Втрачено',
  Damaged: 'Пошкоджено'
};
const STATUS_CLASS = {
  Available: 'badge-ok',
  Borrowed: 'badge-warn',
  Lost: 'badge-bad',
  Damaged: 'badge-grey'
};

function formatDate(iso) {
  if (!iso) return '—';
  return new Date(iso).toLocaleDateString('uk-UA');
}

function toDateInputValue(date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

function addDays(days) {
  const date = new Date();
  date.setHours(0, 0, 0, 0);
  date.setDate(date.getDate() + days);
  return date;
}

// ---------- Повідомлення ----------

const toastBox = document.getElementById('toast');
let toastTimer = null;

function showToast(message, isError = false) {
  toastBox.textContent = message;
  toastBox.className = isError ? 'error' : '';
  toastBox.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { toastBox.hidden = true; }, isError ? 6000 : 3000);
}

// ---------- Запити до API ----------

// Перетворює відповідь-помилку сервера на короткий текст.
function errorText(status, data) {
  let text = null;
  if (typeof data === 'string' && data) text = data;                      // BadRequest("...") / Conflict("...")
  else if (data && data.errors) text = Object.values(data.errors).flat().join('; '); // помилки валідації DTO
  else if (data && data.error) text = data.error;                         // наш ExceptionHandlingMiddleware
  else if (data && data.title) text = data.title;                         // NotFound() та ін.
  return text ? `${status}: ${text}` : `Помилка ${status}`;
}

async function api(method, url, body) {
  const options = { method, headers: {} };
  if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }

  let response;
  try {
    response = await fetch(url, options);
  } catch {
    throw new Error('Немає зв’язку із сервером. Перевірте, чи запущено API.');
  }

  const text = await response.text();
  let data = null;
  if (text) {
    try { data = JSON.parse(text); } catch { data = text; }
  }
  if (!response.ok) throw new Error(errorText(response.status, data));
  return data;
}

// ---------- Таблиця ----------

// columns: [{ title, value: row => рядок або елемент }]
// actions: row => [{ label, onClick, danger }]
function renderTable(container, columns, rows, actions) {
  container.replaceChildren();
  if (rows.length === 0) {
    container.append(h('div', { class: 'empty' }, 'Записів немає'));
    return;
  }

  const head = h('tr', {}, columns.map(c => h('th', {}, c.title)));
  if (actions) head.append(h('th'));

  const body = rows.map(row => {
    const tr = h('tr', { class: row._rowClass }, columns.map(c => h('td', {}, c.value(row))));
    if (actions) {
      const buttons = actions(row).map(a =>
        h('button', {
          type: 'button',
          class: 'btn btn-small' + (a.danger ? ' btn-danger' : ''),
          onclick: a.onClick
        }, a.label));
      tr.append(h('td', { class: 'actions' }, buttons));
    }
    return tr;
  });

  container.append(h('div', { class: 'table-wrap' },
    h('table', {}, [h('thead', {}, head), h('tbody', {}, body)])));
}

// ---------- Діалогова форма ----------

const dialog = document.getElementById('formDialog');
const dialogForm = document.getElementById('dialogForm');
const dialogFields = document.getElementById('dialogFields');
const dialogError = document.getElementById('dialogError');
let dialogSubmit = null;
let dialogDefinition = [];

document.getElementById('dialogCancel').addEventListener('click', () => dialog.close());

// fields: [{ name, label, type, required, options, min, max, maxlength, optional }]
// type: text | email | number | date | select (рядкове значення) |
//       idselect (числовий id) | multiselect (масив id)
function openForm(title, fields, initial, onSubmit) {
  document.getElementById('dialogTitle').textContent = title;
  dialogError.hidden = true;
  dialogFields.replaceChildren();
  dialogDefinition = fields;
  dialogSubmit = onSubmit;

  for (const f of fields) {
    const value = initial[f.name];
    let control;

    if (f.type === 'multiselect') {
      const selected = value || [];
      control = h('div', { class: 'checks' }, f.options.map(o =>
        h('label', {}, [
          h('input', {
            type: 'checkbox', name: f.name, value: o.value,
            checked: selected.includes(o.value)
          }),
          o.label
        ])));
    } else if (f.type === 'select' || f.type === 'idselect') {
      control = h('select', { name: f.name, required: f.required }, [
        h('option', { value: '' }, '— оберіть —'),
        ...f.options.map(o => h('option', {
          value: o.value,
          selected: String(o.value) === String(value ?? '')
        }, o.label))
      ]);
    } else {
      control = h('input', {
        type: f.type, name: f.name, required: f.required,
        min: f.min, max: f.max, maxlength: f.maxlength,
        value: value ?? ''
      });
    }

    dialogFields.append(h('div', { class: 'field' }, [
      h('label', { for: f.type === 'multiselect' ? undefined : f.name }, f.label),
      control
    ]));
    // для select/input зв'язуємо label через id
    if (control.tagName !== 'DIV') control.id = f.name;
  }

  dialog.showModal();
}

function readForm() {
  const result = {};
  for (const f of dialogDefinition) {
    if (f.type === 'multiselect') {
      result[f.name] = [...dialogForm.querySelectorAll(`input[name="${f.name}"]:checked`)]
        .map(i => Number(i.value));
      continue;
    }
    const raw = dialogForm.elements[f.name].value.trim();
    if (f.type === 'number' || f.type === 'idselect') result[f.name] = raw === '' ? 0 : Number(raw);
    else if (raw === '' && f.optional) result[f.name] = null;
    else result[f.name] = raw;
  }
  return result;
}

dialogForm.addEventListener('submit', async event => {
  event.preventDefault();
  if (!dialogForm.reportValidity()) return;
  dialogError.hidden = true;
  try {
    await dialogSubmit(readForm());
    dialog.close();
  } catch (error) {
    // помилка сервера (400/404/409) показується у формі, форма лишається відкритою
    dialogError.textContent = error.message;
    dialogError.hidden = false;
  }
});

// ---------- Довідкові списки для випадаючих меню ----------

const asOptions = (list, label) => list.map(item => ({ value: item.id, label: label(item) }));

async function lookups() {
  const [publishers, authors, genres] = await Promise.all([
    api('GET', '/api/publishers'),
    api('GET', '/api/authors'),
    api('GET', '/api/genres')
  ]);
  return { publishers, authors, genres };
}

// ---------- Спільні шматки: панель інструментів і видалення ----------

async function removeItem(url, question, reload) {
  if (!confirm(question)) return;
  try {
    await api('DELETE', url);
    showToast('Видалено');
    await reload();
  } catch (error) {
    showToast(error.message, true);
  }
}

function searchBox(placeholder, onInput) {
  return h('input', { type: 'search', placeholder, 'aria-label': placeholder, oninput: onInput });
}

// =====================================================================
// Вкладка «Книги»
// =====================================================================

async function renderBooks(view) {
  const list = h('div');
  let books = [];
  let query = '';

  const draw = () => {
    const q = query.toLowerCase();
    const shown = books.filter(b =>
      !q || [b.title, b.isbn, b.publisherName, ...b.authors, ...b.genres]
        .join(' ').toLowerCase().includes(q));
    count.textContent = `Показано ${shown.length} з ${books.length}`;
    renderTable(list, [
      { title: 'Назва', value: b => b.title },
      { title: 'Автори', value: b => b.authors.join(', ') },
      { title: 'Жанри', value: b => b.genres.join(', ') },
      { title: 'Рік', value: b => b.publishYear },
      { title: 'Стор.', value: b => b.pages },
      { title: 'ISBN', value: b => b.isbn },
      { title: 'Видавець', value: b => b.publisherName },
      { title: 'Примірників', value: b => b.copiesCount }
    ], shown, b => [
      { label: 'Редагувати', onClick: () => editBook(b) },
      { label: 'Видалити', danger: true, onClick: () => removeItem(`/api/books/${b.id}`, `Видалити книгу «${b.title}»?`, load) }
    ]);
  };

  const load = async () => {
    try {
      books = await api('GET', '/api/books');
      draw();
    } catch (error) {
      showToast(error.message, true);
    }
  };

  const bookFields = async () => {
    const { publishers, authors, genres } = await lookups();
    return [
      { name: 'title', label: 'Назва', type: 'text', required: true, maxlength: 200 },
      { name: 'publishYear', label: 'Рік видання', type: 'number', required: true, min: 1400, max: 2100 },
      { name: 'pages', label: 'Кількість сторінок', type: 'number', required: true, min: 1, max: 10000 },
      { name: 'isbn', label: 'ISBN', type: 'text', required: true, maxlength: 20 },
      { name: 'publisherId', label: 'Видавець', type: 'idselect', required: true, options: asOptions(publishers, p => p.name) },
      { name: 'authorIds', label: 'Автори', type: 'multiselect', options: asOptions(authors, a => a.fullName) },
      { name: 'genreIds', label: 'Жанри', type: 'multiselect', options: asOptions(genres, g => g.name) }
    ];
  };

  const addBook = async () => {
    try {
      const fields = await bookFields();
      openForm('Нова книга', fields, {}, async values => {
        await api('POST', '/api/books', values);
        showToast('Книгу додано');
        await load();
      });
    } catch (error) { showToast(error.message, true); }
  };

  const editBook = async book => {
    try {
      const fields = await bookFields();
      // API повертає імена авторів і жанрів, тому id шукаємо за назвою
      const authorOptions = fields.find(f => f.name === 'authorIds').options;
      const genreOptions = fields.find(f => f.name === 'genreIds').options;
      const initial = {
        title: book.title, publishYear: book.publishYear, pages: book.pages,
        isbn: book.isbn, publisherId: book.publisherId,
        authorIds: authorOptions.filter(o => book.authors.includes(o.label)).map(o => o.value),
        genreIds: genreOptions.filter(o => book.genres.includes(o.label)).map(o => o.value)
      };
      openForm('Редагування книги', fields, initial, async values => {
        await api('PUT', `/api/books/${book.id}`, values);
        showToast('Зміни збережено');
        await load();
      });
    } catch (error) { showToast(error.message, true); }
  };

  // Додавання книги через збережену процедуру usp_AddBookWithAuthor:
  // рядок у Book і рядок у BookAuthor створюються однією транзакцією.
  const addBookProcedure = async () => {
    try {
      const { publishers, authors } = await lookups();
      const fields = [
        { name: 'title', label: 'Назва', type: 'text', required: true, maxlength: 200 },
        { name: 'publishYear', label: 'Рік видання', type: 'number', required: true, min: 1400, max: 2100 },
        { name: 'pages', label: 'Кількість сторінок', type: 'number', required: true, min: 1, max: 10000 },
        { name: 'isbn', label: 'ISBN', type: 'text', required: true, maxlength: 20 },
        { name: 'publisherId', label: 'Видавець', type: 'idselect', required: true, options: asOptions(publishers, p => p.name) },
        { name: 'authorId', label: 'Автор', type: 'idselect', required: true, options: asOptions(authors, a => a.fullName) }
      ];
      openForm('Нова книга (збережена процедура)', fields, {}, async values => {
        await api('POST', '/api/books/with-author', values);
        showToast('Книгу й зв’язок з автором додано процедурою');
        await load();
      });
    } catch (error) { showToast(error.message, true); }
  };

  const count = h('span', { class: 'count' });
  view.append(
    h('div', { class: 'toolbar' }, [
      searchBox('Пошук: назва, автор, жанр, ISBN…', e => { query = e.target.value; draw(); }),
      count,
      h('span', { class: 'spacer' }),
      h('button', { type: 'button', class: 'btn', onclick: addBookProcedure }, 'Додати (процедура)'),
      h('button', { type: 'button', class: 'btn btn-primary', onclick: addBook }, 'Додати книгу')
    ]),
    list
  );
  await load();
}

// =====================================================================
// Вкладка «Примірники»
// =====================================================================

async function renderCopies(view) {
  const list = h('div');
  let copies = [];
  let statusFilter = '';

  const draw = () => {
    const shown = copies.filter(c => !statusFilter || c.status === statusFilter);
    renderTable(list, [
      { title: 'Інвентарний №', value: c => c.inventoryNumber },
      { title: 'Книга', value: c => c.bookTitle },
      { title: 'Статус', value: c => h('span', { class: 'badge ' + STATUS_CLASS[c.status] }, STATUS_TEXT[c.status] || c.status) }
    ], shown, c => [
      { label: 'Редагувати', onClick: () => openCopyForm(c) },
      { label: 'Видалити', danger: true, onClick: () => removeItem(`/api/bookcopies/${c.id}`, `Видалити примірник ${c.inventoryNumber}?`, load) }
    ]);
  };

  const load = async () => {
    try {
      copies = await api('GET', '/api/bookcopies');
      draw();
    } catch (error) { showToast(error.message, true); }
  };

  const openCopyForm = async copy => {
    try {
      const books = await api('GET', '/api/books');
      const fields = [
        { name: 'bookId', label: 'Книга', type: 'idselect', required: true, options: asOptions(books, b => b.title) },
        { name: 'inventoryNumber', label: 'Інвентарний номер', type: 'text', required: true, maxlength: 30 },
        { name: 'status', label: 'Статус', type: 'select', required: true,
          options: Object.entries(STATUS_TEXT).map(([value, label]) => ({ value, label })) }
      ];
      const initial = copy
        ? { bookId: copy.bookId, inventoryNumber: copy.inventoryNumber, status: copy.status }
        : { status: 'Available' };
      openForm(copy ? 'Редагування примірника' : 'Новий примірник', fields, initial, async values => {
        if (copy) await api('PUT', `/api/bookcopies/${copy.id}`, values);
        else await api('POST', '/api/bookcopies', values);
        showToast(copy ? 'Зміни збережено' : 'Примірник додано');
        await load();
      });
    } catch (error) { showToast(error.message, true); }
  };

  const filter = h('select', { 'aria-label': 'Фільтр за статусом', onchange: e => { statusFilter = e.target.value; draw(); } }, [
    h('option', { value: '' }, 'Усі статуси'),
    ...Object.entries(STATUS_TEXT).map(([value, label]) => h('option', { value }, label))
  ]);

  view.append(
    h('div', { class: 'toolbar' }, [
      filter,
      h('span', { class: 'spacer' }),
      h('button', { type: 'button', class: 'btn btn-primary', onclick: () => openCopyForm(null) }, 'Додати примірник')
    ]),
    list
  );
  await load();
}

// =====================================================================
// Вкладка «Читачі»
// =====================================================================

async function renderReaders(view) {
  const list = h('div');
  let readers = [];
  let query = '';

  const draw = () => {
    const q = query.toLowerCase();
    const shown = readers.filter(r => !q || [r.fullName, r.email, r.phone || ''].join(' ').toLowerCase().includes(q));
    renderTable(list, [
      { title: 'ПІБ', value: r => r.fullName },
      { title: 'Email', value: r => r.email },
      { title: 'Телефон', value: r => r.phone || '—' }
    ], shown, r => [
      { label: 'Редагувати', onClick: () => openReaderForm(r) },
      { label: 'Видалити', danger: true, onClick: () => removeItem(`/api/readers/${r.id}`, `Видалити читача ${r.fullName}?`, load) }
    ]);
  };

  const load = async () => {
    try {
      readers = await api('GET', '/api/readers');
      draw();
    } catch (error) { showToast(error.message, true); }
  };

  const openReaderForm = reader => {
    const fields = [
      { name: 'fullName', label: 'ПІБ', type: 'text', required: true, maxlength: 150 },
      { name: 'email', label: 'Email', type: 'email', required: true, maxlength: 100 },
      { name: 'phone', label: 'Телефон (необов’язково)', type: 'text', optional: true, maxlength: 20 }
    ];
    const initial = reader ? { fullName: reader.fullName, email: reader.email, phone: reader.phone } : {};
    openForm(reader ? 'Редагування читача' : 'Новий читач', fields, initial, async values => {
      if (reader) await api('PUT', `/api/readers/${reader.id}`, values);
      else await api('POST', '/api/readers', values);
      showToast(reader ? 'Зміни збережено' : 'Читача додано');
      await load();
    });
  };

  view.append(
    h('div', { class: 'toolbar' }, [
      searchBox('Пошук: ПІБ, email, телефон…', e => { query = e.target.value; draw(); }),
      h('span', { class: 'spacer' }),
      h('button', { type: 'button', class: 'btn btn-primary', onclick: () => openReaderForm(null) }, 'Додати читача')
    ]),
    list
  );
  await load();
}

// =====================================================================
// Вкладка «Позики»
// =====================================================================

async function renderLoans(view) {
  const list = h('div');
  let filter = 'all';
  const urls = { all: '/api/loans', active: '/api/loans/active', overdue: '/api/loans/overdue' };
  const filterNames = { all: 'Усі', active: 'Активні', overdue: 'Прострочені' };
  const filterButtons = {};

  const isOverdue = l => !l.returnDate && new Date(l.dueDate) < addDays(0);

  const load = async () => {
    try {
      const loans = await api('GET', urls[filter]);
      loans.forEach(l => { l._rowClass = isOverdue(l) ? 'overdue' : ''; });
      renderTable(list, [
        { title: '№', value: l => l.id },
        { title: 'Книга', value: l => l.bookTitle },
        { title: 'Інв. №', value: l => l.inventoryNumber },
        { title: 'Читач', value: l => l.readerName },
        { title: 'Видано', value: l => formatDate(l.loanDate) },
        { title: 'Повернути до', value: l => formatDate(l.dueDate) },
        { title: 'Повернуто', value: l => formatDate(l.returnDate) },
        { title: 'Стан', value: l => l.returnDate
            ? h('span', { class: 'badge badge-ok' }, 'Повернено')
            : isOverdue(l)
              ? h('span', { class: 'badge badge-bad' }, 'Прострочено')
              : h('span', { class: 'badge badge-warn' }, 'На руках') }
      ], loans, l => l.returnDate ? [] : [
        { label: 'Повернути', onClick: () => returnLoan(l) }
      ]);
    } catch (error) { showToast(error.message, true); }
  };

  const setFilter = async name => {
    filter = name;
    for (const [key, button] of Object.entries(filterButtons)) button.classList.toggle('active', key === name);
    await load();
  };

  const returnLoan = async loan => {
    try {
      await api('POST', `/api/loans/${loan.id}/return`);
      showToast(`Повернуто: ${loan.bookTitle}`);
      await load();
    } catch (error) { showToast(error.message, true); }
  };

  const issue = async () => {
    try {
      const [copies, readers] = await Promise.all([api('GET', '/api/bookcopies'), api('GET', '/api/readers')]);
      const free = copies.filter(c => c.status === 'Available');
      if (free.length === 0) { showToast('Немає вільних примірників', true); return; }
      const fields = [
        { name: 'bookCopyId', label: 'Примірник (лише вільні)', type: 'idselect', required: true,
          options: asOptions(free, c => `${c.bookTitle} — ${c.inventoryNumber}`) },
        { name: 'readerId', label: 'Читач', type: 'idselect', required: true, options: asOptions(readers, r => r.fullName) },
        { name: 'dueDate', label: 'Повернути до', type: 'date', required: true, min: toDateInputValue(addDays(1)) }
      ];
      openForm('Видати книгу', fields, { dueDate: toDateInputValue(addDays(14)) }, async values => {
        await api('POST', '/api/loans', values);
        showToast('Книгу видано');
        await load();
      });
    } catch (error) { showToast(error.message, true); }
  };

  const toolbar = h('div', { class: 'toolbar' }, [
    ...Object.entries(filterNames).map(([key, name]) => {
      const button = h('button', { type: 'button', class: 'btn' + (key === filter ? ' active' : ''), onclick: () => setFilter(key) }, name);
      filterButtons[key] = button;
      return button;
    }),
    h('span', { class: 'spacer' }),
    h('button', { type: 'button', class: 'btn btn-primary', onclick: issue }, 'Видати книгу')
  ]);

  view.append(toolbar, list);
  await load();
}

// =====================================================================
// Вкладки-довідники: Автори, Жанри, Видавці (однакова будова)
// =====================================================================

function simpleEntityTab({ url, titleField, titleLabel, columnTitle, newTitle, editTitle, deleteQuestion, maxlength }) {
  return async function (view) {
    const list = h('div');

    const load = async () => {
      try {
        const items = await api('GET', url);
        renderTable(list, [
          { title: '№', value: i => i.id },
          { title: columnTitle, value: i => i[titleField] }
        ], items, i => [
          { label: 'Редагувати', onClick: () => openItemForm(i) },
          { label: 'Видалити', danger: true, onClick: () => removeItem(`${url}/${i.id}`, deleteQuestion(i[titleField]), load) }
        ]);
      } catch (error) { showToast(error.message, true); }
    };

    const openItemForm = item => {
      const fields = [{ name: titleField, label: titleLabel, type: 'text', required: true, maxlength }];
      openForm(item ? editTitle : newTitle, fields, item ? { [titleField]: item[titleField] } : {}, async values => {
        if (item) await api('PUT', `${url}/${item.id}`, values);
        else await api('POST', url, values);
        showToast(item ? 'Зміни збережено' : 'Додано');
        await load();
      });
    };

    view.append(
      h('div', { class: 'toolbar' }, [
        h('span', { class: 'spacer' }),
        h('button', { type: 'button', class: 'btn btn-primary', onclick: () => openItemForm(null) }, 'Додати')
      ]),
      list
    );
    await load();
  };
}

const renderAuthors = simpleEntityTab({
  url: '/api/authors', titleField: 'fullName', titleLabel: 'ПІБ автора', columnTitle: 'ПІБ',
  newTitle: 'Новий автор', editTitle: 'Редагування автора', maxlength: 100,
  deleteQuestion: name => `Видалити автора ${name}?`
});
const renderGenres = simpleEntityTab({
  url: '/api/genres', titleField: 'name', titleLabel: 'Назва жанру', columnTitle: 'Жанр',
  newTitle: 'Новий жанр', editTitle: 'Редагування жанру', maxlength: 100,
  deleteQuestion: name => `Видалити жанр ${name}?`
});
const renderPublishers = simpleEntityTab({
  url: '/api/publishers', titleField: 'name', titleLabel: 'Назва видавця', columnTitle: 'Видавець',
  newTitle: 'Новий видавець', editTitle: 'Редагування видавця', maxlength: 100,
  deleteQuestion: name => `Видалити видавця ${name}?`
});

// =====================================================================
// Вкладки і запуск
// =====================================================================

const TABS = [
  { id: 'books', title: 'Книги', render: renderBooks },
  { id: 'copies', title: 'Примірники', render: renderCopies },
  { id: 'readers', title: 'Читачі', render: renderReaders },
  { id: 'loans', title: 'Позики', render: renderLoans },
  { id: 'authors', title: 'Автори', render: renderAuthors },
  { id: 'genres', title: 'Жанри', render: renderGenres },
  { id: 'publishers', title: 'Видавці', render: renderPublishers }
];

const tabsNav = document.getElementById('tabs');
const view = document.getElementById('view');

async function openTab(id) {
  const tab = TABS.find(t => t.id === id) || TABS[0];
  for (const button of tabsNav.children) button.classList.toggle('active', button.dataset.id === tab.id);
  view.replaceChildren();
  history.replaceState(null, '', '#' + tab.id);
  await tab.render(view);
}

for (const tab of TABS) {
  tabsNav.append(h('button', { type: 'button', 'data-id': tab.id, onclick: () => openTab(tab.id) }, tab.title));
}

openTab(location.hash.slice(1));
