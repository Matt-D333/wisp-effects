// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only
// This list lives only in the current page. Links, preview frames and
// Windows preferences never receive a palette name from here.
(() => {
  "use strict";
  Wisp.palettes = ($, current, load, matches) => {
    const saved = new Map();
    const list = $("myPalettes"), label = $("paletteLabel");
    const row = $("paletteActions"), edit = $("paletteEdit");
    const name = $("paletteName"), confirm = $("confirmPalette"), hint = $("paletteHint");
    let owner, draft, action, selected;
    const key = text => text.trim().toUpperCase();

    function rebuild() {
      const entries = Array.from(draft.values()).sort((a, b) =>
          a.name.localeCompare(b.name, undefined, {sensitivity:"base"}));
      list.replaceChildren(new Option(entries.length ? "Choose a palette" : "No saved palettes", ""));
      for (const entry of entries) list.add(new Option(entry.name, key(entry.name)));
      label.textContent = "My palettes" + (entries.length ? " (" + entries.length + ")" : "");
      list.disabled = !entries.length;
      $("addPalette").disabled = entries.length >= 128;
    }
    function sync(mix) {
      const hit = k => draft.has(k) && matches(draft.get(k).mix, mix);
      if (!hit(selected)) selected = Array.from(draft.keys()).find(hit) || "";
      list.value = selected;
      $("renamePalette").disabled = $("removePalette").disabled = !selected;
      return selected && draft.get(selected).name;
    }
    function begin(id) {
      owner = id;
      selected = "";
      draft = new Map(saved.get(owner));
      $("paletteShelf").open = false;
      rebuild();
      closeEdit();
    }
    function validate() {
      const value = name.value.trim(), id = key(value);
      const duplicate = draft.has(id) && !(action === "Rename" && id === selected);
      const invalid = /[=\p{Cc}\p{Cs}\p{Cf}\p{Zl}\p{Zp}]/u.test(value);
      confirm.disabled = action !== "Remove" &&
        (!id || value.length > 32 || duplicate || invalid || (action === "Rename" && value === draft.get(id)?.name));
      hint.textContent = action === "Remove" ? "Remove “" + draft.get(selected).name + "” from this theme?"
          : duplicate ? "That name is taken in this theme."
          : invalid ? "Choose a name without a line break or an equals sign."
          : "Up to 32 characters. This list lasts until you leave or reload.";
    }
    function startEdit(kind) {
      action = kind;
      name.value = kind === "Rename" ? draft.get(selected).name : "";
      name.hidden = kind === "Remove";
      confirm.textContent = kind;
      edit.hidden = false;
      row.hidden = true;
      $("applyColours").disabled = true;
      for (const group of [$("swatches"), $("channels")]) group.inert = true;
      validate();
      if (name.hidden) $("cancelPalette").focus();
      else {
        name.focus();
        name.select();
      }
    }
    function closeEdit() {
      action = null;
      name.value = "";
      edit.hidden = true;
      row.hidden = false;
      $("applyColours").disabled = false;
      for (const group of [$("swatches"), $("channels")]) group.inert = false;
      hint.textContent = "“Use colours” keeps this list until you leave or reload.";
    }
    function focusList() {
      (list.disabled ? $("addPalette") : list).focus({preventScroll:true});
    }
    function accept() {
      if (!action || confirm.disabled) return;
      const mix = current(), title = name.value.trim();
      if (action !== "Add") draft.delete(selected);
      selected = action === "Remove" ? "" : key(title);
      if (selected) draft.set(selected, {name:title, mix});
      closeEdit();
      rebuild();
      load(mix);
      focusList();
    }
    list.onchange = () => {
      if (!list.value) return sync(current());
      selected = list.value;
      load(draft.get(selected).mix);
    };
    $("addPalette").onclick = () => startEdit("Add");
    $("renamePalette").onclick = () => startEdit("Rename");
    $("removePalette").onclick = () => startEdit("Remove");
    $("cancelPalette").onclick = () => { closeEdit(); focusList(); };
    $("paletteShelf").ontoggle = () => {
      if (!$("paletteShelf").open && action) closeEdit();
    };
    name.oninput = validate;
    edit.onkeydown = e => {
      if (e.isComposing) return;
      if (e.key === "Enter" && e.target === name) {
        e.preventDefault();
        accept();
      } else if (e.key === "Escape") {
        e.preventDefault();
        e.stopPropagation();
        closeEdit();
        focusList();
      }
    };
    confirm.onclick = accept;
    return {
      begin, sync,
      commit() { saved.set(owner, draft); },
      end() { closeEdit(); draft = null; list.replaceChildren(); }
    };
  };
})();
