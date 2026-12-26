(function ($) {
    if (!$.validator) {
        return;
    }

    $.extend($.validator.messages, {
        required: "Acest câmp este obligatoriu.",
        remote: "Corectează valoarea acestui câmp.",
        email: "Introdu o adresă de email validă.",
        url: "Introdu un URL valid (ex: https://exemplu.ro).",
        date: "Introdu o dată validă.",
        dateISO: "Introdu o dată validă (format AAAA-LL-ZZ).",
        number: "Introdu un număr valid.",
        digits: "Introdu doar cifre.",
        equalTo: "Valorile introduse nu coincid.",
        maxlength: $.validator.format("Nu poți introduce mai mult de {0} caractere."),
        minlength: $.validator.format("Introdu cel puțin {0} caractere."),
        rangelength: $.validator.format("Introdu între {0} și {1} caractere."),
        range: $.validator.format("Introdu o valoare între {0} și {1}."),
        max: $.validator.format("Introdu o valoare mai mică sau egală cu {0}."),
        min: $.validator.format("Introdu o valoare mai mare sau egală cu {0}.")
    });

    $.validator.setDefaults({
        highlight: function (element) {
            $(element).addClass("is-invalid");
        },
        unhighlight: function (element) {
            $(element).removeClass("is-invalid");
        }
    });

    function resolveOtherInput(element, otherName) {
        var elementName = element.name || "";
        var dotIndex = elementName.lastIndexOf(".");
        var fullOtherName = dotIndex >= 0
            ? elementName.substring(0, dotIndex + 1) + otherName
            : otherName;

        var $form = $(element.form);
        var $target = $form.find("[name='" + fullOtherName.replace(/'/g, "\\'") + "']");
        if ($target.length === 0) {
            $target = $form.find("[name='" + otherName.replace(/'/g, "\\'") + "']");
        }
        return $target;
    }

    $.validator.addMethod("dateafter", function (value, element, params) {
        if (this.optional(element) || !value) {
            return true;
        }

        var $other = resolveOtherInput(element, params.other);
        if ($other.length === 0) {
            return true;
        }

        var otherValue = $other.val();
        if (!otherValue) {
            return true;
        }

        var endTimestamp = Date.parse(value);
        var startTimestamp = Date.parse(otherValue);
        if (Number.isNaN(endTimestamp) || Number.isNaN(startTimestamp)) {
            return true;
        }

        return params.allowEqual
            ? endTimestamp >= startTimestamp
            : endTimestamp > startTimestamp;
    });

    if ($.validator.unobtrusive) {
        $.validator.unobtrusive.adapters.add("dateafter", ["other", "allowequal"], function (options) {
            options.rules["dateafter"] = {
                other: options.params.other,
                allowEqual: String(options.params.allowequal).toLowerCase() === "true"
            };
            if (options.message) {
                options.messages["dateafter"] = options.message;
            }
        });
    }

    $(function () {
        $("[data-val-dateafter-other]").each(function () {
            var endInput = this;
            var otherName = $(endInput).attr("data-val-dateafter-other");
            if (!otherName || !endInput.form) {
                return;
            }

            var $other = resolveOtherInput(endInput, otherName);
            $other.on("change input", function () {
                var $end = $(endInput);
                if ($end.val() && $(endInput.form).data("validator")) {
                    $end.valid();
                }
            });
        });

        $("form").each(function () {
            var $form = $(this);
            if ($form.find("[data-val='true']").length > 0 && !$form.data("validator") && $.validator.unobtrusive) {
                $.validator.unobtrusive.parse($form);
            }

            var validator = $form.data("validator");
            if (validator) {
                validator.settings.ignore = ":hidden";
            }
        });
    });
})(jQuery);
