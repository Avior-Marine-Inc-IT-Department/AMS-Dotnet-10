async function setupPersonal(root, signal) {
    const desktop = matchMedia("(min-width: 992px)");
    const urls = root.dataset;
    const headers = () => ({ "X-Crew-Layout": desktop.matches ? "desktop" : "mobile" });
    const groups = [
        ["account", "PersonalDetails", "Personal information", ["LastName","FirstName","MiddleName","SRNnumber","SeaCrewNumber","Bday","BPlace","Gender","CivilStatus","MotherMaiden"]],
        ["account", "Photo", "Profile photo", ["Photo"]],
        ["phone", "PersonalDetails", "Contact information", ["ContactNumber","EmailAddress","Address","City"]],
        ["access", "PersonalDetails", "Government identifiers", ["SSS","PhilHealth","Pagibig","TIN"]],
        ["work", "PersonalDetails", "Crew status and availability", ["CrewStatus","Availability"]],
        ["work", "Employment", "Employment status", ["EmploymentStatus"]],
        ["work", "Placement", "Placement", ["RankID","FleetID","PrincipalID","VesselID","AviorStatus"]],
        ["notes", "Remark", "Remarks", ["Remarks","ExtraRemark"]]
    ];
    const labels = {
        LastName:"Last name", FirstName:"First name", MiddleName:"Middle name", SRNnumber:"SRN", SeaCrewNumber:"SeaCrew number",
        Bday:"Birth date", BPlace:"Birthplace", CivilStatus:"Civil status", MotherMaiden:"Mother’s maiden name",
        ContactNumber:"Contact number", EmailAddress:"Email", CrewStatus:"Crew status", EmploymentStatus:"Employment status",
        RankID:"Rank", FleetID:"Fleet", PrincipalID:"Principal", VesselID:"Vessel", AviorStatus:"Avior status",
        ExtraRemark:"Description", Pagibig:"Pag-IBIG", kind:"NRE type", license:"Higher license", Photo:"Choose photo"
    };
    const options = {
        Gender:["MALE","FEMALE"], CivilStatus:["SINGLE","MARRIED","SEPARATED","WIDOW"],
        CrewStatus:["NEW CREW","EX-CREW"], EmploymentStatus:["ACTIVE","INACTIVE"],
        AviorStatus:["ON-VACATION","NOT ASSIGNED","ASSIGNED","ON-BOARD","SICKNESS"],
        Remarks:["WITH HIGHER LICENSE","PROMOTABLE","DEMOTED","NRE","INJURY","P&I","LEGAL","TRANSFERRED","ASSESSMENT","PERSONAL","DOCUMENT UPDATE","GENERAL"],
        kind:["FOR PRINCIPAL ONLY","FOR AVIOR"]
    };
    const required = ["FirstName","MiddleName","LastName","Bday","BPlace","Address","City","Photo","RankID","FleetID","EmploymentStatus","AviorStatus","CrewStatus","Gender","CivilStatus"];
    const limits = { SRNnumber:10, SeaCrewNumber:12, SSS:10, PhilHealth:12, Pagibig:12, TIN:12, City:95, Address:95 };
    const make = (tag, text, cls) => {
        const el = document.createElement(tag);
        if (cls) el.className = cls;
        if (text) el.textContent = text;
        return el;
    };
    const action = (label, cls) => Object.assign(make("button",label,cls),{type:"button"});
    async function get(url) {
        const response = await fetch(url,{headers:headers(),cache:"no-store",redirect:"error",signal});
        if (!response.ok) throw new Error();
        return response.json();
    }
    let active, saving = false;
    function close() {
        if (!active) return;
        active.form.remove();
        active.section.querySelector("dl").hidden = false;
        active.trigger.focus();
        active = null;
    }
    desktop.addEventListener("change", () => {
        if (!desktop.matches) {
            close();
            root.querySelectorAll(".profile-edit").forEach(button => button.remove());
        }
        else if (!root.querySelector(".profile-edit")) setupPersonalControls();
    },{signal});
    window.addEventListener("beforeunload", event => {
        if (active) { event.preventDefault(); event.returnValue = true; }
    },{signal});
    async function setupPersonalControls() {
        try {
            const access = await get(urls.access);
            root.querySelector("#government").hidden = !access.reveal;
            if (!access.edit || !desktop.matches) return;
            const view = await get(urls.open);
            if (!desktop.matches || signal.aborted || root.querySelector(".profile-edit")) return;
            for (const section of root.querySelectorAll("[data-profile-panel]")) {
                const available = groups.filter(([icon,,,keys]) =>
                    icon === section.dataset.profilePanel && keys.some(key => view.allowed.includes(key)));
                if (!available.length) continue;
                const trigger = action("Edit","profile-edit");
                const summary = section.querySelector("summary");
                trigger.setAttribute("aria-label","Edit " + summary.textContent.trim());
                summary.lastElementChild.before(trigger);
                trigger.onclick = event => {
                    event.preventDefault();
                    if (saving || !desktop.matches) return;
                    if (active && !confirm("Discard your unsaved changes?")) return;
                    close();
                    section.open = true;
                    const form = make("form",null,"personal-editor");
                    form.autocomplete = "off";
                    form.setAttribute("aria-label",trigger.getAttribute("aria-label"));
                    section.querySelector("dl").hidden = true;
                    section.append(form);
                    active = {form,trigger,section};
                    render(available,available[0],view);
                };
            }
        } catch { if (!signal.aborted) announce("Profile controls unavailable. Refresh to retry."); }
    }

    async function render(groups,group,view) {
        const {form} = active;
        const [,operation,title,keys] = group;
        const fields = keys.filter(k => view.allowed.includes(k));
        const body = make("div",null,"personal-inputs");
        const notice = make("p",null,"edit-notice");
        notice.setAttribute("role","alert");
        const footer = make("div",null,"edit-footer");
        const cancel = action("Cancel");
        const save = make("button","Save changes","edit-save");
        save.disabled = true;
        cancel.onclick = close;
        footer.append(cancel,save);
        form.replaceChildren();
        form.onsubmit = e => e.preventDefault();
        if (groups.length > 1) {
            const choices = make("div",null,"edit-groups");
            for (const item of groups) {
                const button = action(item[2]);
                button.setAttribute("aria-pressed",String(item === group));
                button.onclick = () => {
                    if (saving || item === group || (form.dataset.dirty && !confirm("Discard your unsaved changes?"))) return;
                    render(groups,item,view);
                };
                choices.append(button);
            }
            form.append(choices);
        }
        form.append(body,notice,footer);
        form.dataset.dirty = "";

        const controls = new Map();
        const government = group[0] === "access";
        if (government) body.append(make("p","Enter only the numbers you want to replace. Blank fields keep the current values."));
        if (operation === "Photo") body.append(make("p","JPEG or PNG up to 5 MiB and 4096 pixels per side."));
        if (view.values.Remarks === "NRE" && operation !== "Remark")
            body.append(make("p","Saving with an NRE remark sets employment to inactive."));
        try {
            const lists = {};
            const fetchKeys = fields.filter(k => k.endsWith("ID") || k === "Remarks");
            if (fetchKeys.length) notice.textContent = "Loading choices…";
            await Promise.all(fetchKeys.map(async key => {
                lists[key === "Remarks" ? "license" : key] = await get(urls.choices + "?field=" + key);
            }));
            if (!body.isConnected) return;
            notice.textContent = "";
            for (const key of operation === "Remark" ? [...fields,"kind","license"] : fields) {
                const row = make("label");
                row.append(make("span",labels[key] || key));
                const value = String(view.values[key] ?? "");
                const list = lists[key] || options[key];
                const input = make(list ? "select" : key === "ExtraRemark" ? "textarea" : "input");
                if (list) {
                    input.add(new Option("—",""));
                    for (const option of list) input.add(new Option(option.name ?? option,option.id ?? option));
                    if (value && ![...input.options].some(o => o.value === value)) input.add(new Option(value,value));
                } else if (key === "Photo") {
                    input.type = "file";
                    input.accept = "image/jpeg,image/png";
                    const preview = make("img");
                    preview.alt = "New profile photo";
                    preview.hidden = true;
                    input.onchange = () => {
                        const file = input.files[0];
                        preview.hidden = true;
                        input.setCustomValidity(file?.size > 5242880 ? "Choose a file no larger than 5 MiB." : "");
                        if (!file || !input.validity.valid) return;
                        const reader = new FileReader();
                        reader.onload = () => { preview.src = reader.result; preview.hidden = false; };
                        reader.readAsDataURL(file);
                    };
                    body.append(preview);
                } else {
                    if (key === "Bday" || key === "Availability") input.type = "date";
                    if (key === "EmailAddress") input.type = "email";
                    if (key !== "EmailAddress" && key !== "ExtraRemark") input.maxLength = limits[key] || 50;
                    if (government || key === "SRNnumber") {
                        input.inputMode = "numeric";
                        input.pattern = government ? "[0-9]+" : "[0-9]{10}";
                        input.title = government ? "Digits only" : "Enter all 10 digits";
                        if (government) { input.type = "password"; input.autocomplete = "new-password"; input.placeholder = "Unchanged"; }
                    }
                }
                input.required = required.includes(key) && (value !== "" || key === "Photo");
                input.value = value;
                controls.set(key,input);
                row.append(input);
                body.append(row);
            }
        } catch { notice.textContent = "Could not load choices. Cancel and try again."; return; }
        if (operation === "Remark") {
            const remark = controls.get("Remarks");
            const sync = () => {
                for (const [key,match] of [["kind","NRE"],["license","WITH HIGHER LICENSE"]]) {
                    const input = controls.get(key);
                    input.parentElement.hidden = input.disabled = remark.value !== match;
                    input.required = !input.disabled;
                }
                const description = controls.get("ExtraRemark");
                description.required = !!remark.value;
                if (!remark.value) description.value = "";
            };
            remark.onchange = sync;
            sync();
        }
        controls.values().next().value.focus({preventScroll:true});
        save.disabled = false;
        let request = crypto.randomUUID();
        form.oninput = () => { form.dataset.dirty = "yes"; request = crypto.randomUUID(); };
        form.onsubmit = async event => {
            event.preventDefault();
            if (saving || !desktop.matches) return;
            const data = new FormData(root.querySelector("#number-request"));
            data.set("operation",operation);
            data.set("request",request);
            data.set("version",view.version);
            let changed = false;
            for (const [key,input] of controls) {
                if (input.disabled) continue;
                if (key === "Photo") {
                    data.set("photo",input.files[0]);
                    if (view.pictureId != null) data.set("pictureId",view.pictureId);
                    if (view.digest) data.set("digest",view.digest);
                } else {
                    if (operation !== "Remark" && input.value === String(view.values[key] ?? "")) continue;
                    data.set(key,input.value);
                }
                changed = true;
            }
            if (!changed) { close(); return; }
            saving = true;
            form.inert = true;
            save.textContent = "Saving…";
            notice.textContent = "";
            let applied = false;
            try {
                const response = await fetch(urls.save,{method:"POST",body:data,headers:headers(),redirect:"error",signal});
                const result = await response.json().catch(() => ({}));
                if (!response.ok) {
                    notice.textContent = result.warnings === "ServiceLink" ? "Check the contract and assignment link with Admin." :
                        ({400:"Check the entered values and required fields.",403:"Editing is no longer permitted.",
                        404:"This record is no longer available.",409:"This record changed. Refresh before editing again.",
                        413:"Choose a smaller photo."})[response.status] || "Save failed. Try again.";
                    return;
                }
                applied = true;
                const fresh = await fetch(location.href,{signal,cache:"no-store",redirect:"error"});
                if (fresh.status === 404) { close(); location.replace(root.dataset.list); return; }
                const page = new DOMParser().parseFromString(await fresh.text(),"text/html");
                if (!fresh.ok || !page.querySelector("#personal")) throw new Error();
                close();
                document.querySelector(".crew-identity").replaceWith(page.querySelector(".crew-identity"));
                document.querySelector(".photo-viewer")?.remove();
                if (page.querySelector(".photo-viewer")) document.querySelector(".crew").append(page.querySelector(".photo-viewer"));
                setupIdentity();
                lifetime.abort();
                panel.replaceChildren(page.querySelector("#personal"));
                setupSection();
                const duplicates = [];
                if (result.warnings?.includes("DuplicateSrn")) duplicates.push("SRN");
                if (result.warnings?.includes("DuplicateSeaCrew")) duplicates.push("SeaCrew number");
                announce(duplicates.length ? "Saved. Duplicate " + duplicates.join(" and ") + " found." :
                    result.outcome === "Unchanged" ? "No changes." : title + " saved.");
            } catch {
                notice.textContent = applied ? "Saved. Refresh to see the updated profile." : "Save could not be confirmed. Retry or refresh.";
            } finally {
                saving = false;
                form.inert = false;
                save.disabled = applied;
                save.textContent = "Save changes";
            }
        };
    }
    await setupPersonalControls();
}
