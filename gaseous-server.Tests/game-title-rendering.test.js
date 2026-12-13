const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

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
    addEventListener() {}
    setAttribute() {}
    querySelector(selector) {
        if (selector === '#card-rating') throw stopAfterTitle;
        if (!this.elements.has(selector)) this.elements.set(selector, new Element());
        return this.elements.get(selector);
    }
}

const stopAfterTitle = new Error('stop after the game title is rendered');
const title = '<img src=x onerror=alert(1)> & Game';

function findByClass(element, name) {
    if (element.classList.has(name)) return element;
    for (const child of element.children) {
        const found = findByClass(child, name);
        if (found) return found;
    }
}

function loadScript(name, globals, exports) {
    const script = fs.readFileSync(path.join(__dirname, '../gaseous-server/wwwroot/scripts', name), 'utf8');
    return vm.runInContext(`${script}\n${exports}`, vm.createContext(globals));
}

function assertText(element, expected) {
    assert.equal(element.textContent, expected);
    assert.deepEqual(element.htmlWrites, []);
}

test('library and wide game tiles render game titles as text', async () => {
    const globals = { document: { createElement: () => new Element() }, window: {} };
    const [GameIcon, WideGameIcon] = loadScript('rendergames.js', globals, '[GameIcon, WideGameIcon]');
    const data = { metadataMapId: 1, name: title };
    const gameTile = await new GameIcon(data).Render(true, false, false, []);
    const wideTile = await new WideGameIcon(data).Render(true, false, false, []);
    assertText(findByClass(gameTile, 'game_tile_label'), title);
    assertText(findByClass(wideTile, 'game_tile_wide_title'), title);
});

test('game card heading and title render as text', async () => {
    const globals = {
        document: { createElement: () => new Element(), body: new Element() },
        sessionStorage: { setItem() {} },
        fetch: async url => url.startsWith('/pages/')
            ? { text: async () => '<div></div>' }
            : { json: async () => ({ name: title }) },
        console: { log() {} }
    };
    const [Card, GameCard] = loadScript('cards.js', globals, '[Card, GameCard]');
    Card.prototype.SetBackgroundImage = () => {};
    const gameCard = new GameCard(1);
    await assert.rejects(gameCard.ShowCard(), error => error === stopAfterTitle);
    assertText(gameCard.card.cardHeader, title);
    assertText(gameCard.card.cardBody.querySelector('#card-title'), title);

    gameCard.card.SetHeader('Settings & preferences', true);
    assertText(gameCard.card.cardHeader, 'Settings & preferences');
});
