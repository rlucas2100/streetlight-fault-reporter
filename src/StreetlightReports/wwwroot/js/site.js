// Streetlight Reports: progressive enhancement.
// Every page works without this file. When JavaScript is available, it adds:
//   1. focus management for error summaries and banners
//   2. live character counts on long text boxes
//   3. a show/hide button for password fields
//   4. protection against accidental double submission

// 1. Move focus to the error summary or banner, so keyboard and screen reader users
//    hear what happened first.
const autofocusTarget = document.querySelector('[data-autofocus]');
if (autofocusTarget) {
  autofocusTarget.focus();
}

// Clicking a link in the error summary focuses the field and keeps its question in view.
document.querySelectorAll('.error-summary a[href^="#"]').forEach((link) => {
  link.addEventListener('click', (event) => {
    const input = document.getElementById(decodeURIComponent(link.hash.slice(1)));
    if (!input) {
      return;
    }
    event.preventDefault();

    // For radios, scroll to the question (the legend). For other fields, to the label.
    const isChoice = input.type === 'radio' || input.type === 'checkbox';
    const question = isChoice
      ? input.closest('fieldset')?.querySelector('legend')
      : document.querySelector(`label[for="${CSS.escape(input.id)}"]`);

    (question ?? input).scrollIntoView();
    input.focus({ preventScroll: true });
  });
});

// 2. Character counts, based on the GOV.UK Design System pattern. The visible count is
//    hidden from screen readers; a separate live region reads it out once typing pauses.
document.querySelectorAll('[data-character-count]').forEach((group) => {
  const textarea = group.querySelector('textarea');
  const info = group.querySelector('.character-count__info');
  const max = Number(group.dataset.maxlength);
  if (!textarea || !info || !max) {
    return;
  }

  // Screen readers still announce "You can enter up to 500 characters" as the field's hint.
  info.classList.add('visually-hidden');

  const visibleStatus = document.createElement('div');
  visibleStatus.className = 'hint character-count__status';
  visibleStatus.setAttribute('aria-hidden', 'true');

  const liveStatus = document.createElement('div');
  liveStatus.className = 'visually-hidden';
  liveStatus.setAttribute('aria-live', 'polite');

  info.after(visibleStatus, liveStatus);

  const describe = () => {
    const remaining = max - textarea.value.length;
    const plural = (n) => (n === 1 ? 'character' : 'characters');
    return remaining >= 0
      ? { text: `You have ${remaining} ${plural(remaining)} remaining`, over: false }
      : { text: `You have ${-remaining} ${plural(-remaining)} too many`, over: true };
  };

  let announceTimer;
  const update = (announce) => {
    const { text, over } = describe();
    visibleStatus.textContent = text;
    visibleStatus.classList.toggle('character-count__status--over', over);
    clearTimeout(announceTimer);
    if (announce) {
      announceTimer = setTimeout(() => { liveStatus.textContent = text; }, 1000);
    }
  };

  textarea.addEventListener('input', () => update(true));
  update(false);
});

// 3. Show or hide a password. Being able to check what you typed helps everyone,
//    especially people with dyslexia or motor impairments (WCAG 3.3.8).
document.querySelectorAll('[data-password-toggle]').forEach((wrapper) => {
  const input = wrapper.querySelector('input[type="password"]');
  if (!input) {
    return;
  }

  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'button button--secondary password-toggle';
  button.setAttribute('aria-controls', input.id);

  const status = document.createElement('div');
  status.className = 'visually-hidden';
  status.setAttribute('aria-live', 'polite');

  const show = (visible, announce) => {
    input.type = visible ? 'text' : 'password';
    button.textContent = visible ? 'Hide' : 'Show';
    button.setAttribute('aria-label', visible ? 'Hide password' : 'Show password');
    if (announce) {
      status.textContent = visible ? 'Your password is visible' : 'Your password is hidden';
    }
  };

  button.addEventListener('click', () => show(input.type === 'password', true));

  // Always send the form with the password hidden, so browsers don't store it as plain text.
  input.form?.addEventListener('submit', () => show(false, false));

  wrapper.append(button, status);
  show(false, false);
});

// 4. Ignore a second click on a submit button within one second, so a double click
//    cannot send the same report twice.
document.querySelectorAll('form').forEach((form) => {
  form.addEventListener('submit', (event) => {
    if (!form.querySelector('[data-prevent-double-click]')) {
      return;
    }
    if (form.dataset.submitting === 'true') {
      event.preventDefault();
      return;
    }
    form.dataset.submitting = 'true';
    setTimeout(() => { delete form.dataset.submitting; }, 1000);
  });
});
