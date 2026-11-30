document.addEventListener("DOMContentLoaded", function () {
    var form = document.querySelector("form[data-tomt]");
    var dataEl = document.getElementById("linjeval");
    var fran = document.querySelector("[data-fran]");
    var till = document.querySelector("[data-till]");
    if (!form || !dataEl || !fran || !till) {
        return;
    }

    var linjer = JSON.parse(dataEl.textContent);
    var valtTill = till.dataset.valt || "";

    function fyll() {
        var traffar = fran.value
            ? linjer.filter(function (l) { return l.fran === fran.value; })
            : (form.dataset.tomt === "alla" ? linjer : []);
        var namn = [];
        traffar.forEach(function (l) {
            if (namn.indexOf(l.till) === -1 && l.till !== fran.value) {
                namn.push(l.till);
            }
        });
        namn.sort(function (a, b) { return a.localeCompare(b, "sv"); });

        var nu = till.value || valtTill;
        var tomText = form.dataset.tomt === "alla" ? "Alla" : "Välj destination";
        till.innerHTML = "";
        var tom = document.createElement("option");
        tom.value = "";
        tom.textContent = tomText;
        till.appendChild(tom);
        namn.forEach(function (n) {
            var option = document.createElement("option");
            option.value = n;
            option.textContent = n;
            if (n === nu) {
                option.selected = true;
            }
            till.appendChild(option);
        });
        valtTill = "";
    }

    fran.addEventListener("change", fyll);

    var byt = document.querySelector("[data-byt]");
    if (byt) {
        byt.addEventListener("click", function () {
            var franVarde = fran.value;
            var tillVarde = till.value;
            if (!franVarde || !tillVarde) {
                return;
            }
            var finns = false;
            for (var i = 0; i < fran.options.length; i++) {
                if (fran.options[i].value === tillVarde) {
                    finns = true;
                }
            }
            if (!finns) {
                return;
            }
            fran.value = tillVarde;
            till.value = "";
            valtTill = franVarde;
            fyll();
        });
    }

    fyll();
});
