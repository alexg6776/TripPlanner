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

        $.validator.unobtrusive.adapters.add("filesize", ["max"], function (options) {
            var maxBytes = Number(options.params.max);
            if (!Number.isNaN(maxBytes) && maxBytes > 0) {
                options.rules["filesize"] = maxBytes;
                if (options.message) {
                    options.messages["filesize"] = options.message;
                }
            }
        });

        $.validator.unobtrusive.adapters.add("fileext", ["exts"], function (options) {
            if (options.params.exts) {
                options.rules["fileext"] = options.params.exts;
                if (options.message) {
                    options.messages["fileext"] = options.message;
                }
            }
        });
    }

    $.validator.addMethod("filesize", function (value, element, maxBytes) {
        if (this.optional(element) || !element.files || element.files.length === 0) {
            return true;
        }
        var file = element.files[0];
        return file.size <= maxBytes;
    });

    $.validator.addMethod("fileext", function (value, element, allowedExts) {
        if (this.optional(element) || !element.files || element.files.length === 0) {
            return true;
        }
        var fileName = (element.files[0].name || "").toLowerCase();
        var list = String(allowedExts).toLowerCase().split(",");
        return list.some(function (ext) {
            return ext && fileName.endsWith(ext.trim());
        });
    });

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
