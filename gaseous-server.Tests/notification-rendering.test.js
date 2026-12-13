const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

test('import notifications render filenames as text', () => {
    class Element {
        constructor() {
            this.children = [];
            this.classList = new Set();
            this.textContent = '';
            this.htmlWrites = [];
        }

        set innerHTML(value) { this.htmlWrites.push(value); }
        appendChild(child) { this.children.push(child); }
    }

    const script = fs.readFileSync(path.join(__dirname, '../gaseous-server/wwwroot/scripts/notifications.js'), 'utf8');
    const context = vm.createContext({ document: { createElement: () => new Element() } });
    const createItem = vm.runInContext(`${script}\ncreateNotificationPanelItem`, context);

    for (const filename of ['Game & Friends.zip', '<svg onload=alert(1)>.zip']) {
        const row = createItem({ filename, lastupdated: '2026-01-02T03:04:05Z' });
        const [name, date] = row.children;
        assert.ok(name.classList.has('notification_item_name'));
        assert.equal(name.textContent, filename);
        assert.deepEqual(name.htmlWrites, []);
        assert.equal(date.htmlWrites[0], new Date('2026-01-02T03:04:05Z').toLocaleString());
    }
});
