class rominfodialog {
    constructor(gameId, romId) {
        this.gameId = gameId;
        this.romId = romId;
        this.CallbackOk = null;
        this.CallbackCancel = null;
        this.CallbackDelete = null;
    }

    async open() {
        // Create the modal
        this.dialog = await new Modal("rominfo");
        await this.dialog.BuildModal();

        // Load the rom information
        let isDeleteable = true;
        await this.#fetchData(this, function (callingObject, data) {
            console.log(data);
            // populate the dialog with the rom information
            callingObject.dialog.modalElement.querySelector('#modal-header-text').textContent = data.name;
            callingObject.dialog.modalElement.querySelector('#rominfo_library').textContent = data.library.name;
            callingObject.dialog.modalElement.querySelector('#rominfo_platform').textContent = data.platform;
            callingObject.dialog.modalElement.querySelector('#rominfo_size').textContent = formatBytes(data.size, 2);
            callingObject.dialog.modalElement.querySelector('#rominfo_type').textContent = rominfodialog.getRomType(data.romType);
            callingObject.dialog.modalElement.querySelector('#rominfo_mediatype').textContent = data.romTypeMedia;
            callingObject.dialog.modalElement.querySelector('#rominfo_medialabel').textContent = data.mediaLabel;
            callingObject.dialog.modalElement.querySelector('#rominfo_md5').textContent = data.md5 ? data.md5 : (window.lang ? window.lang.translate('generic.na') : 'N/A');
            callingObject.dialog.modalElement.querySelector('#rominfo_sha1').textContent = data.sha1 ? data.sha1 : (window.lang ? window.lang.translate('generic.na') : 'N/A');
            callingObject.dialog.modalElement.querySelector('#rominfo_sha256').textContent = data.sha256 ? data.sha256 : (window.lang ? window.lang.translate('generic.na') : 'N/A');
            callingObject.dialog.modalElement.querySelector('#rominfo_crc').textContent = data.crc ? data.crc : (window.lang ? window.lang.translate('generic.na') : 'N/A');
            callingObject.dialog.modalElement.querySelector('#rominfo_signaturematch').textContent = data.signatureSource;
            callingObject.dialog.modalElement.querySelector('#rominfo_signaturetitle').textContent = data.signatureSourceGameTitle;

            // let fixPlatformSelect = callingObject.dialog.modalElement.querySelector('#properties_fixplatform');
            // let fixGameSelect = callingObject.dialog.modalElement.querySelector('#properties_fixgame');
            // if (data.platformId == 0) {
            //     callingObject.dialog.modalElement.querySelector('#rominfo_metadata_match_none').checked = true;
            //     fixPlatformSelect.setAttribute('disabled', 'disabled');
            //     fixGameSelect.setAttribute('disabled', 'disabled');
            // } else {
            //     callingObject.dialog.modalElement.querySelector('#rominfo_metadata_match_match').checked = true;
            //     fixPlatformSelect.innerHTML = "<option value='" + data.platformId + "' selected='selected'>" + data.platform + "</option>";
            //     if (data.gameId != 0) {
            //         fixGameSelect.innerHTML = "<option value='" + data.gameId + "' selected='selected'>" + data.game + "</option>";
            //     }
            //     fixPlatformSelect.removeAttribute('disabled');
            //     fixGameSelect.removeAttribute('disabled');
            // }

            if (data.library.isDefaultLibrary == false) {
                isDeleteable = false;
            }

            // populate the attributes field, and zip tab
            let attributesTable = document.createElement('table');
            let zipTable = document.createElement('table');
            zipTable.setAttribute('cellspacing', 0);
            zipTable.style.width = '100%';
            if (data.attributes) {
                if (!data.attributes.hasOwnProperty("ZipContents")) {
                    callingObject.dialog.removeTab("tab2");
                }
                for (const [key, value] of Object.entries(data.attributes)) {
                    let row = attributesTable.insertRow();
                    switch (key) {
                        case "ZipContents":
                            let zipRow = zipTable.insertRow();
                            zipRow.classList.add("romrow");
                            let zipCell1 = document.createElement('th');
                            zipCell1.classList.add("romcell");
                            zipCell1.innerHTML = window.lang ? window.lang.translate('rominfo.zip.table.header.file_name') : 'File Name';
                            zipRow.appendChild(zipCell1);
                            let zipCell2 = document.createElement('th');
                            zipCell2.classList.add("romcell");
                            zipCell2.innerHTML = window.lang ? window.lang.translate('rominfo.zip.table.header.size') : 'Size';
                            zipRow.appendChild(zipCell2);

                            let zipContents = JSON.parse(value);
                            for (let i = 0; i < zipContents.length; i++) {
                                let zipBody = zipTable.createTBody();
                                zipBody.classList.add("romrow");

                                // file name and size row
                                let zipRow = zipBody.insertRow();
                                let zipCell1 = zipRow.insertCell();
                                zipCell1.classList.add("romcell");
                                zipCell1.textContent = zipContents[i].FilePath + '/' + zipContents[i].FileName;
                                let zipCell2 = zipRow.insertCell();
                                zipCell2.classList.add("romcell");
                                zipCell2.innerHTML = formatBytes(zipContents[i].Size, 2);

                                // hash values
                                let hashRow = zipBody.insertRow();
                                let hashCell1 = hashRow.insertCell();
                                hashCell1.classList.add("romcell");
                                const naText = window.lang ? window.lang.translate('generic.na') : 'N/A';
                                hashCell1.appendChild(document.createTextNode('MD5: ' + (zipContents[i].Hash.md5hash ? zipContents[i].Hash.md5hash : naText)));
                                hashCell1.appendChild(document.createElement('br'));
                                hashCell1.appendChild(document.createTextNode('SHA1: ' + (zipContents[i].Hash.sha1hash ? zipContents[i].Hash.sha1hash : naText)));
                                hashCell1.appendChild(document.createElement('br'));
                                hashCell1.appendChild(document.createTextNode('SHA256: ' + (zipContents[i].Hash.sha256hash ? zipContents[i].Hash.sha256hash : naText)));
                                hashCell1.appendChild(document.createElement('br'));
                                hashCell1.appendChild(document.createTextNode('CRC: ' + (zipContents[i].Hash.crc32hash ? zipContents[i].Hash.crc32hash : naText)));
                                hashCell1.colSpan = 2;
                                hashCell1.setAttribute('style', 'padding-left: 20px;');

                                // signature selector
                                if (zipContents[i].isSignatureSelector == true) {
                                    let selectorRow = zipBody.insertRow();
                                    let selectorCell1 = selectorRow.insertCell();
                                    selectorCell1.classList.add("romcell");
                                    selectorCell1.innerHTML = window.lang ? window.lang.translate('rominfo.zip.selector.used_to_match') : 'This hash was used to match this archive';
                                    selectorCell1.colSpan = 2;
                                    selectorCell1.setAttribute('style', 'padding-left: 20px;');
                                }

                            }
                            break;
                        default:
                            let cell1 = row.insertCell();
                            cell1.textContent = rominfodialog.convertTOSECAttributeName(key);
                            let cell2 = row.insertCell();
                            cell2.textContent = value;
                            break;
                    }
                }
            }

            callingObject.dialog.modalElement.querySelector('#rominfo_signatureattributes').appendChild(attributesTable);
            callingObject.dialog.modalElement.querySelector('#tab2').appendChild(zipTable);
        });

        // // setup the fix match tab
        // this.dialog.modalElement.querySelector('#rominfo_metadata_match_none').addEventListener('click', function () {
        //     let fixPlatformSelect = document.querySelector('#properties_fixplatform');
        //     let fixGameSelect = document.querySelector('#properties_fixgame');
        //     $(fixPlatformSelect).prop('disabled', true);
        //     $(fixGameSelect).prop('disabled', true);
        // });
        // this.dialog.modalElement.querySelector('#rominfo_metadata_match_match').addEventListener('click', function () {
        //     let fixPlatformSelect = document.querySelector('#properties_fixplatform');
        //     let fixGameSelect = document.querySelector('#properties_fixgame');
        //     $(fixPlatformSelect).prop('disabled', false);
        //     $(fixGameSelect).prop('disabled', false);
        // });
        // this.setFixPlatformDropDown(this);
        // this.setFixGameDropDown(this);

        // create the delete button
        if (isDeleteable == true) {
            let deleteButton = new ModalButton(window.lang ? window.lang.translate('generic.delete') : 'Delete', 2, this, function (callingObject) {
                const deleteWindow = new MessageBox(window.lang ? window.lang.translate('rominfo.delete.title') : 'Delete ROM', window.lang ? window.lang.translate('rominfo.delete.message') : 'Are you sure you want to delete this ROM and any associated save states?');

                let deleteButton = new ModalButton(window.lang ? window.lang.translate('generic.delete') : 'Delete', 2, callingObject, function (callingObject) {
                    ajaxCall('/api/v1.1/Games/' + callingObject.gameId + '/roms/' + callingObject.romId, 'DELETE', function (result) {
                        if (callingObject.CallbackDelete == null) {
                            window.location.reload();
                        } else {
                            callingObject.CallbackDelete(result);
                            deleteWindow.msgDialog.close();
                            callingObject.dialog.close();
                        }
                    });
                });
                deleteWindow.addButton(deleteButton);

                let cancelButton = new ModalButton(window.lang ? window.lang.translate('generic.cancel') : 'Cancel', 0, deleteWindow, function (callingObject) {
                    callingObject.msgDialog.close();
                });
                deleteWindow.addButton(cancelButton);

                deleteWindow.open();
            });
            this.dialog.addButton(deleteButton);
        }

        // create the ok button
        let okButton = new ModalButton(window.lang ? window.lang.translate('generic.ok') : 'OK', 1, this, function (callingObject) {
            // disable buttons
            callingObject.dialog.disableButtons();

            // // get save data
            // let fixIGDBPlatformValue = 0;
            // let fixIGDBGameValue = 0;

            // // IGDB metadata
            // let fixIGDBMetadataMatch = callingObject.dialog.modalElement.querySelector('#rominfo_metadata_match_match');
            // let fixIGDBPlatformSelect = callingObject.dialog.modalElement.querySelector('#properties_fixplatform');
            // let fixIGDBGameSelect = callingObject.dialog.modalElement.querySelector('#properties_fixgame');
            // if (fixIGDBMetadataMatch.checked) {
            //     let selectedPlatform = $(fixIGDBPlatformSelect).select2('data');
            //     let selectedGame = $(fixIGDBGameSelect).select2('data');

            //     if (selectedPlatform == undefined || selectedPlatform == null || selectedPlatform.length == 0) {
            //         fixIGDBPlatformValue = 0;
            //         fixIGDBGameValue = 0;
            //     } else {
            //         fixIGDBPlatformValue = selectedPlatform[0].id;
            //         if (selectedGame == undefined || selectedGame == null || selectedGame.length == 0) {
            //             fixIGDBGameValue = 0;
            //         } else {
            //             fixIGDBGameValue = selectedGame[0].id;
            //         }
            //     }
            // }

            // ajaxCall('/api/v1.1/Games/' + callingObject.gameId + '/roms/' + callingObject.romId + '?NewPlatformId=' + fixIGDBPlatformValue + '&NewGameId=' + fixIGDBGameValue, 'PATCH', function (result) {
            //     if (callingObject.CallbackOk == null) {
            //         window.location.reload();
            //     } else {
            //         callingObject.CallbackOk(result);
            //         callingObject.dialog.close();
            //     }
            // });

            if (callingObject.CallbackCancel != null) {
                callingObject.CallbackCancel();
            }
            callingObject.dialog.close();
        });
        this.dialog.addButton(okButton);

        // // create the cancel button
        // let cancelButton = new ModalButton("Cancel", 0, this, function (callingObject) {
        //     if (callingObject.CallbackCancel != null) {
        //         callingObject.CallbackCancel();
        //     }
        //     callingObject.dialog.close();
        // });
        // this.dialog.addButton(cancelButton);

        // show the dialog
        await this.dialog.open();
    }

    async #fetchData(callingObject, callback) {
        const response = await fetch("/api/v1.1/Games/" + this.gameId + "/roms/" + this.romId);
        const data = await response.json();

        callback(callingObject, data);
    }

    static getRomType(typeId) {
        switch (typeId) {
            case 1:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.optical_media') : 'Optical media';
            case 2:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.magnetic_media') : 'Magnetic media';
            case 3:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.individual_files') : 'Individual files';
            case 4:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.individual_pars') : 'Individual pars';
            case 5:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.tape_based_media') : 'Tape based media';
            case 6:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.side_of_media') : 'Side of the media';
            case 0:
            default:
                return window.lang ? window.lang.translate('rominfo.get_rom_type.media_type_unknown') : 'Media type is unknown';
        }
    }

    static convertTOSECAttributeName(attributeName) {
        let tosecAttributeNames = {
            "cr": window.lang ? window.lang.translate('rominfo.tosec.cr') : 'Cracked',
            "f": window.lang ? window.lang.translate('rominfo.tosec.f') : 'Fixed',
            "h": window.lang ? window.lang.translate('rominfo.tosec.h') : 'Hacked',
            "m": window.lang ? window.lang.translate('rominfo.tosec.m') : 'Modified',
            "p": window.lang ? window.lang.translate('rominfo.tosec.p') : 'Pirated',
            "t": window.lang ? window.lang.translate('rominfo.tosec.t') : 'Trained',
            "tr": window.lang ? window.lang.translate('rominfo.tosec.tr') : 'Translated',
            "o": window.lang ? window.lang.translate('rominfo.tosec.o') : 'Over Dump',
            "u": window.lang ? window.lang.translate('rominfo.tosec.u') : 'Under Dump',
            "v": window.lang ? window.lang.translate('rominfo.tosec.v') : 'Virus',
            "b": window.lang ? window.lang.translate('rominfo.tosec.b') : 'Bad Dump',
            "a": window.lang ? window.lang.translate('rominfo.tosec.a') : 'Alternate',
            "!": window.lang ? window.lang.translate('rominfo.tosec.exclamation') : 'Known Verified Dump'
        };

        if (attributeName in tosecAttributeNames) {
            return tosecAttributeNames[attributeName];
        } else {
            return attributeName;
        }
    }

    setFixPlatformDropDown(callingObject) {
        $('#properties_fixplatform').select2({
            minimumInputLength: 3,
            placeholder: window.lang ? window.lang.translate('rominfo.placeholder.platform') : 'Platform',
            allowClear: true,
            ajax: {
                url: '/api/v1.1/Search/Platform',
                data: function (params) {
                    let query = {
                        SearchString: params.term
                    }

                    // Query parameters will be ?SearchString=[term]
                    return query;
                },
                processResults: function (data) {
                    let arr = [];

                    for (let i = 0; i < data.length; i++) {
                        arr.push({
                            id: data[i].id,
                            text: data[i].name
                        });
                    }

                    return {
                        results: arr
                    };

                }
            }
        });

        $('#properties_fixplatform').on('select2:select', function (e) {
            let platformData = e.params.data;

            let gameValue = $('#properties_fixgame').empty().select2('data');
            if (gameValue) {
                callingObject.setFixGameDropDown(callingObject);
            }
        });
    }

    setFixGameDropDown(callingObject) {
        $('#properties_fixgame').select2({
            minimumInputLength: 3,
            placeholder: window.lang ? window.lang.translate('rominfo.placeholder.game') : 'Game',
            allowClear: true,
            templateResult: DropDownRenderGameOption,
            ajax: {
                url: '/api/v1.1/Search/Game',
                data: function (params) {
                    let fixplatform = $('#properties_fixplatform').select2('data');

                    let query = {
                        PlatformId: fixplatform[0].id,
                        SearchString: params.term
                    }

                    // Query parameters will be ?SearchString=[term]
                    return query;
                },
                processResults: function (data) {
                    let arr = [];

                    for (let i = 0; i < data.length; i++) {
                        arr.push({
                            id: data[i].id,
                            text: data[i].name,
                            cover: data[i].cover,
                            releaseDate: data[i].firstReleaseDate
                        });
                    }

                    return {
                        results: arr
                    };
                }
            }
        });
    }
}