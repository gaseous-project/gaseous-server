const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

test('ROM details render archive paths and filenames as text', async () => {
    class Element {
        constructor() {
            this.children = [];
            this.classList = new Set();
            this.style = {};
            this.textContent = '';
            this.htmlWrites = [];
            this.elements = new Map();
        }

        set innerHTML(value) { this.htmlWrites.push(value); }
        appendChild(child) { this.children.push(child); }
        setAttribute() {}
        insertRow() { const row = new Element(); this.appendChild(row); return row; }
        insertCell() { const cell = new Element(); this.appendChild(cell); return cell; }
        createTBody() { const body = new Element(); this.appendChild(body); return body; }
        querySelector(selector) {
            if (!this.elements.has(selector)) this.elements.set(selector, new Element());
            return this.elements.get(selector);
        }
    }

    let modal;
    class Modal {
        constructor() { modal = this; this.modalElement = new Element(); }
        async BuildModal() {}
        addButton() {}
        async open() {}
    }

    const entries = [
        { FilePath: 'Games & More', FileName: 'Game.rom', Size: 42, Hash: {} },
        { FilePath: '<svg onload=alert(1)>', FileName: '<img src=x onerror=alert(1)>.rom', Size: 43, Hash: {} }
    ];
    const data = {
        name: '<img src=x onerror=alert(1)>.zip',
        signatureSourceGameTitle: '<svg onload=alert(1)>',
        library: { name: 'Library', isDefaultLibrary: true },
        attributes: { ZipContents: JSON.stringify(entries) }
    };
    const globals = {
        document: { createElement: () => new Element() },
        window: {},
        Modal,
        ModalButton: class {},
        formatBytes: size => `${size} bytes`,
        fetch: async () => ({ json: async () => data }),
        console: { log() {} }
    };
    const script = fs.readFileSync(path.join(__dirname, '../gaseous-server/wwwroot/scripts/rominfo.js'), 'utf8');
    const RomInfoDialog = vm.runInContext(`${script}\nrominfodialog`, vm.createContext(globals));
    await new RomInfoDialog(1, 2).open();

    for (const [selector, value] of [
        ['#modal-header-text', data.name],
        ['#rominfo_signaturetitle', data.signatureSourceGameTitle]
    ]) {
        const element = modal.modalElement.querySelector(selector);
        assert.equal(element.textContent, value);
        assert.deepEqual(element.htmlWrites, []);
    }

    const zipTable = modal.modalElement.querySelector('#tab2').children[0];
    for (const [index, entry] of entries.entries()) {
        const [name, size] = zipTable.children[index + 1].children[0].children;
        assert.equal(name.textContent, `${entry.FilePath}/${entry.FileName}`);
        assert.deepEqual(name.htmlWrites, []);
        assert.equal(size.htmlWrites[0], `${entry.Size} bytes`);
    }
});
