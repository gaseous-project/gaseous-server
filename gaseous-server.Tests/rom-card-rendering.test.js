const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

class Element {
    constructor(tagName = 'div') {
        this.tagName = tagName;
        this.children = [];
        this.classList = new Set();
        this.style = {};
        this.textContent = '';
        this.htmlWrites = [];
        this.elements = new Map();
    }

    set innerHTML(value) { this.htmlWrites.push(value); this.children = []; }
    appendChild(child) { this.children.push(child); }
    addEventListener() {}
    setAttribute() {}
    querySelector(selector) {
        if (!this.elements.has(selector)) this.elements.set(selector, new Element());
        return this.elements.get(selector);
    }
}

function findByClass(element, name) {
    if (element.classList?.has(name)) return element;
    for (const child of element.children) {
        const found = findByClass(child, name);
        if (found) return found;
    }
}

const settle = () => new Promise(resolve => setImmediate(resolve));
const script = fs.readFileSync(path.join(__dirname, '../gaseous-server/wwwroot/scripts/cards.js'), 'utf8');

test('ROM and media group lists render filenames as text', async () => {
    const name = '<img src=x onerror=alert(1)>.rom';
    const group = {
        id: 2, status: 'Completed', roms: [{ name }, { name: 'Disc & 2.rom' }]
    };
    const globals = {
        document: {
            createElement: tag => new Element(tag),
            createTextNode: value => ({ textContent: String(value), children: [] })
        },
        window: { lang: { translate: key => key } },
        fetch: async url => ({
            json: async () => url.includes('/romgroup')
                ? [group]
                : { gameRomItems: [{ id: 1, name, size: 42, romUserFavourite: false }] }
        }),
        formatBytes: String,
        BuildGameLaunchLink: async () => null,
        console
    };
    const GameCardRomList = vm.runInContext(`${script}\nGameCardRomList`, vm.createContext(globals));
    const list = new GameCardRomList({ id: 1, metadataMapId: 1 });
    list.romListContainer = new Element();
    list.mediaGroupContainer = new Element();
    list.LoadRoms();
    list.LoadMediaGroups();
    await settle();

    const romLabel = findByClass(list.romListContainer, 'card-romlist-name');
    assert.equal(romLabel.textContent, name);
    assert.deepEqual(romLabel.htmlWrites, []);

    const groupLabel = findByClass(list.mediaGroupContainer, 'card-romlist-name');
    assert.deepEqual(groupLabel.htmlWrites, []);
    assert.equal(groupLabel.children.length, 3);
    assert.equal(groupLabel.children[0].textContent, name);
    assert.equal(groupLabel.children[1].tagName, 'br');
    assert.equal(groupLabel.children[2].textContent, 'Disc & 2.rom');
});

test('platform labels and metadata mapping header render derived titles as text', async () => {
    const title = '<svg onload=alert(1)>';
    let modal;
    class Modal {
        constructor() { modal = this; this.modalElement = new Element(); }
        async BuildModal() {}
    }
    const fetchError = new Error('stop after the header is built');
    const globals = {
        document: {
            createElement: tag => new Element(tag),
            getElementById: () => ({ style: { display: '' } })
        },
        window: { lang: { translate: (key, values) => `${values[0]} metadata` } },
        Modal,
        fetch: async () => { throw fetchError; },
        console
    };
    const [GameCardPlatformItem, GameCardRomList] = vm.runInContext(
        `${script}\n[GameCardPlatformItem, GameCardRomList]`, vm.createContext(globals)
    );
    const platform = new GameCardPlatformItem('Platform', 1);
    platform.Add({ metadataGameName: title });
    const item = await platform.BuildItem();
    const name = findByClass(item, 'card-platform-gamename');
    assert.equal(name.textContent, title);
    assert.deepEqual(name.htmlWrites, []);

    const list = new GameCardRomList({ metadataGameName: title, metadataMapId: 1 });
    await assert.rejects(list.ShowMetadataMappingModal(), error => error === fetchError);
    const header = modal.modalElement.querySelector('#modal-header-text');
    assert.equal(header.textContent, `${title} metadata`);
    assert.deepEqual(header.htmlWrites, []);
});
