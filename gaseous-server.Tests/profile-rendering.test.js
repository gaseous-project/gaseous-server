const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

class Element {
    constructor() {
        this.children = [];
        this.classList = new Set();
        this._style = {};
        this.textContent = '';
        this.htmlWrites = [];
        this.elements = new Map();
    }

    set innerHTML(value) {
        this.htmlWrites.push(value);
        if (value === '') this.children = [];
    }

    get style() { return this._style; }
    set style(value) { this._style.cssText = value; }
    appendChild(child) { this.children.push(child); }
    addEventListener() {}
    querySelector(selector) {
        if (!this.elements.has(selector)) this.elements.set(selector, new Element());
        return this.elements.get(selector);
    }
}

function loadScript(name, globals, exportedClass) {
    const script = fs.readFileSync(path.join(__dirname, '../gaseous-server/wwwroot/scripts', name), 'utf8');
    const context = vm.createContext(globals);
    return vm.runInContext(`${script}\n${exportedClass}`, context);
}

function findByClass(element, name) {
    if (element.classList.has(name)) return element;
    for (const child of element.children) {
        const found = findByClass(child, name);
        if (found) return found;
    }
}

const settle = () => new Promise(resolve => setImmediate(resolve));

test('profile card and avatar render profile values as text, including refreshes', async () => {
    let profile = {
        displayName: '<img src=x onerror=alert(1)>',
        quip: '<svg onload=alert(1)> & hello',
        nowPlaying: {
            game: { name: '<img src=x onerror=alert(1)>' },
            platform: { name: 'Platform' },
            duration: 1
        }
    };
    let refresh;
    const globals = {
        document: { createElement: () => new Element() },
        fetch: async () => ({ ok: true, json: async () => profile }),
        setInterval: callback => { refresh = callback; },
        hashCode: () => 0,
        intToRGB: () => '000000',
        console
    };
    const [ProfileCard, Avatar] = loadScript('account.js', globals, '[ProfileCard, Avatar]');
    const card = new ProfileCard('profile');
    const avatar = new Avatar('profile', 30, 30, false, true);
    await settle();

    const name = findByClass(card, 'profile-card-display-name');
    const quip = findByClass(card, 'profile-card-quip');
    const avatarName = findByClass(avatar, 'avatar-name');
    assert.equal(name.textContent, profile.displayName);
    assert.equal(quip.textContent, profile.quip);
    assert.equal(avatarName.textContent, profile.displayName);
    assert.deepEqual(name.htmlWrites, []);
    assert.deepEqual(quip.htmlWrites, []);
    assert.deepEqual(avatarName.htmlWrites, []);
    const nowPlayingTitle = findByClass(card, 'profile-card-now-playing-title');
    assert.equal(nowPlayingTitle.textContent, profile.nowPlaying.game.name);
    assert.deepEqual(nowPlayingTitle.htmlWrites, []);

    profile = { displayName: 'Updated <b>name</b>', quip: 'Updated <i>quip</i>' };
    refresh();
    await settle();
    assert.equal(name.textContent, profile.displayName);
    assert.equal(quip.textContent, profile.quip);
    assert.deepEqual(name.htmlWrites, []);
    assert.deepEqual(quip.htmlWrites, []);
});

test('user edit header treats profile name and email as text', async () => {
    for (const scenario of ['profile', 'no-profile', 'profile-error']) {
        const email = '<img src=x onerror=alert(1)>@example.com';
        const displayName = '<svg onload=alert(1)>';
        const user = {
            id: 'user',
            profileId: scenario === 'no-profile' ? '00000000-0000-0000-0000-000000000000' : 'profile',
            emailAddress: email,
            highestRole: 'Player',
            securityProfile: { ageRestrictionPolicy: { maximumAgeRestriction: 'all', includeUnrated: false } }
        };
        let modal;
        class Modal {
            constructor() { modal = this; this.modalElement = new Element(); }
            async BuildModal() {}
            addButton() {}
            open() {}
        }
        const globals = {
            Modal,
            ModalButton: class {},
            PasswordCheck: class {},
            ProfileCard: class { constructor() { return new Element(); } },
            AgeRatingMappings: { AgeGroups: {} },
            document: { createElement: () => new Element() },
            window: {},
            fetch: async url => url.includes('/Account/Users/')
                ? { ok: true, json: async () => user }
                : { ok: scenario !== 'profile-error', json: async () => ({ displayName }) },
            console
        };
        const UserEdit = loadScript('usermgmt.js', globals, 'UserEdit');
        const edit = new UserEdit('user');
        edit.UpdateRolePermissionsDisplay = () => {};
        edit.UpdateAssignedAgeGroupDisplay = () => {};
        await edit.open();

        const header = modal.modalElement.querySelector('#modal-header-text');
        assert.equal(header.textContent, scenario === 'profile' ? `${displayName} (${email})` : email);
        assert.deepEqual(header.htmlWrites, []);
    }
});
