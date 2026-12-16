$(function () {
    // Alternar menú lateral en pantallas pequeñas
    $("#btnSidebarToggle").on("click", function () {
        $("#huellasSidebar").toggleClass("show-mobile");
    });

    // Alternar vista desplegable de JSON en tablas (Pacientes / Expedientes)
    $(document).on("click", ".btn-toggle-json", function () {
        var targetSelector = $(this).data("target");
        var $row = $(targetSelector);
        $row.toggleClass("d-none");

        var $pre = $row.find("pre");
        var raw = $pre.attr("data-raw-json");
        if (raw && !$pre.data("formatted")) {
            try {
                var parsed = JSON.parse(raw);
                $pre.text(JSON.stringify(parsed, null, 2));
            } catch (e) {
                $pre.text(raw);
            }
            $pre.data("formatted", true);
        }
    });

    // Validación en vivo y al enviar para campos que exigen objeto JSON {...}
    $("form[data-validate-json='true']").on("submit", function (e) {
        var allValid = true;
        $(this).find(".json-object-input").each(function () {
            if (!validateJsonObjectInput($(this))) {
                allValid = false;
            }
        });
        if (!allValid) {
            e.preventDefault();
        }
    });

    $(document).on("blur", ".json-object-input", function () {
        validateJsonObjectInput($(this));
    });
});

function validateJsonObjectInput($textarea) {
    var val = ($textarea.val() || "").trim();
    var feedbackSelector = $textarea.data("feedback");
    var $feedback = $(feedbackSelector);

    if (!val) {
        $textarea.val("{}");
        $textarea.removeClass("is-invalid");
        $feedback.text("");
        return true;
    }

    try {
        var parsed = JSON.parse(val);
        if (parsed === null || Array.isArray(parsed) || typeof parsed !== "object") {
            $textarea.addClass("is-invalid");
            $feedback.text("Debe ingresar un objeto JSON con llaves {...}. No se permiten arreglos [...] ni valores simples.");
            return false;
        }
        $textarea.removeClass("is-invalid");
        $feedback.text("");
        return true;
    } catch (err) {
        $textarea.addClass("is-invalid");
        $feedback.text("Sintaxis JSON inválida. Verifique llaves, comillas dobles y comas.");
        return false;
    }
}
