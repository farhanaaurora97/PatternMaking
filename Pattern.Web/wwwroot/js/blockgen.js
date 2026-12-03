// blockgen.js — Block Generator: ease table, AJAX save/reset, generate feedback



(function initBlockGen() {

  const easeList = document.getElementById('ease-list');

  if (!easeList) return;



  const defaults = parseDefaults(easeList.dataset.defaultEase);



  easeList.addEventListener('click', e => {

    const el = e.target.closest('.ease-val');

    if (!el || el.contentEditable === 'true') return;

    el.contentEditable = 'true';

    el.focus();

    const range = document.createRange();

    range.selectNodeContents(el);

    window.getSelection().removeAllRanges();

    window.getSelection().addRange(range);



    el.addEventListener('blur', () => commitEase(el), { once: true });

    el.addEventListener('keydown', ev => { if (ev.key === 'Enter') { ev.preventDefault(); el.blur(); } });

  });



  document.getElementById('btn-reset-ease')?.addEventListener('click', async () => {

    const styleKey = easeList.dataset.style;

    const res = await fetch(`/BlockGenerator/ResetEase?styleKey=${styleKey}`, { method: 'POST' });

    if (res.ok) {

      const updated = await res.json();

      rerenderEase(styleKey, updated);

      toast('Reset', 'Ease values reset to defaults', 'info', '↺');

      hideGenerateResult();

    }

  });



  const btnGen = document.getElementById('btn-generate-block');

  btnGen?.addEventListener('click', async () => {

    const styleKey = easeList.dataset.style || btnGen.dataset.style;

    const label = btnGen.textContent;

    btnGen.disabled = true;

    btnGen.textContent = 'Generating…';

    try {

      const res = await fetch(`/BlockGenerator/GenerateBlock?styleKey=${styleKey}`, { method: 'POST' });

      if (res.ok) {

        const { styleLabel, pieceCount } = await res.json();

        toast('Block generated', `${styleLabel} — ${pieceCount} formulas`, 'success', '⊞');

        showGenerateResult(styleLabel, pieceCount, countCustom(readEaseFromDom()));

      }

    } finally {

      btnGen.disabled = false;

      btnGen.textContent = label?.trim() || '⊞ Generate block';

    }

  });



  document.querySelector('.bg-result__dismiss')?.addEventListener('click', hideGenerateResult);



  async function commitEase(el) {

    el.contentEditable = 'false';

    const raw = parseFloat(String(el.textContent).replace(/cm/i, '').replace(/\+/g, '').trim());

    if (isNaN(raw)) { location.reload(); return; }



    const styleKey = el.dataset.easeStyle;

    const key = el.dataset.easeKey;

    const res = await fetch('/BlockGenerator/SaveEase', {

      method: 'POST',

      headers: { 'Content-Type': 'application/json' },

      body: JSON.stringify({ styleKey, measurementKey: key, value: raw }),

    });

    if (res.ok) {

      const updated = await res.json();

      rerenderEase(styleKey, updated);

      toast('Ease updated', `${key} set to ${formatEase(raw)}`, 'success', '✏️');

    }

  }



  function rerenderEase(styleKey, easeValues) {

    const tbody = document.getElementById('ease-tbody');

    if (!tbody) return;

    tbody.innerHTML = Object.entries(easeValues).map(([k, v]) => rowHtml(k, v, styleKey)).join('');

    updateEaseSummary(easeValues);

  }



  function rowHtml(k, v, styleKey) {

    const cls = v < 0 ? 'ease-neg' : v > 0 ? 'ease-pos' : 'ease-zero';

    const def = defaults[k] ?? 0;

    const custom = Number(def) !== Number(v);

    return `<tr class="${custom ? 'bg-ease-row--custom' : ''}">

      <td class="bg-ease-measure">${k}${custom ? ' <span class="bg-ease-badge">Custom</span>' : ''}</td>

      <td class="bg-ease-default">${formatEase(def)}</td>

      <td class="bg-ease-edit">

        <span class="ease-val ${cls}" data-ease-key="${k}" data-ease-style="${styleKey}">${formatEase(v)}</span>

      </td>

    </tr>`;

  }



  function formatEase(v) {

    const n = Number(v);

    return (n > 0 ? '+' : '') + n + ' cm';

  }



  function parseDefaults(raw) {

    try { return raw ? JSON.parse(raw) : {}; } catch { return {}; }

  }



  function readEaseFromDom() {

    const out = {};

    document.querySelectorAll('#ease-tbody .ease-val').forEach(el => {

      const key = el.dataset.easeKey;

      const raw = parseFloat(String(el.textContent).replace(/cm/i, '').replace(/\+/g, '').trim());

      if (key && !isNaN(raw)) out[key] = raw;

    });

    return out;

  }



  function countCustom(easeValues) {

    return Object.entries(easeValues).filter(([k, v]) => Number(defaults[k] ?? 0) !== Number(v)).length;

  }



  function updateEaseSummary(easeValues) {

    const el = document.getElementById('bg-ease-summary');

    if (!el) return;

    const n = Object.keys(easeValues).length;

    const c = countCustom(easeValues);

    el.textContent = c > 0 ? `${n} measurements · ${c} customized` : `${n} measurements`;

  }



  function showGenerateResult(styleLabel, pieceCount, customCount) {

    const box = document.getElementById('bg-generate-result');

    if (!box) return;

    const time = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });

    box.style.display = '';

    box.innerHTML = `

      <div class="bg-result__icon" aria-hidden="true">⊞</div>

      <div class="bg-result__body">

        <div class="bg-result__title">${styleLabel} block generated</div>

        <p class="bg-result__meta"><strong>${pieceCount}</strong> drafting formulas · <strong>${customCount}</strong> custom ease value${customCount === 1 ? '' : 's'} · <span class="bg-result__time">${time}</span></p>

      </div>

      <button type="button" class="bg-result__dismiss" title="Dismiss" aria-label="Dismiss">×</button>`;

    box.querySelector('.bg-result__dismiss')?.addEventListener('click', hideGenerateResult);

  }



  function hideGenerateResult() {

    const box = document.getElementById('bg-generate-result');

    if (box) { box.style.display = 'none'; box.innerHTML = ''; }

  }



})();

