// Patient Portal: Dynamic doctor & schedule loader for appointment booking
(function ($) {
    'use strict';

    $(function () {
        const $form = $('#bookAppointmentForm');
        if (!$form.length) {
            return;
        }

        const doctorsUrl = $form.data('doctors-url');
        const schedulesUrl = $form.data('schedules-url');
        const $specialtySelect = $('#specialtySelect');
        const $doctorSelect = $('#DoctorId');
        const $scheduleContainer = $('#doctorScheduleContainer');
        const $scheduleList = $('#doctorScheduleList');

        function loadDoctorSchedules() {
            const doctorId = $doctorSelect.val();

            if (!doctorId) {
                $scheduleContainer.addClass('d-none');
                return;
            }

            $.getJSON(schedulesUrl, { doctorId: doctorId }, function (data) {
                $scheduleList.empty();

                if (data.length === 0) {
                    $scheduleList.append(
                        '<li class="list-group-item text-danger border-0 px-0">' +
                        'عفواً، الطبيب ليس لديه مواعيد عمل مسجلة حالياً.' +
                        '</li>'
                    );
                } else {
                    $.each(data, function (_, item) {
                        $scheduleList.append(
                            '<li class="list-group-item d-flex justify-content-between align-items-center border-0 px-0 py-2 border-bottom">' +
                            '<span class="fw-bold"><i class="bi bi-calendar2-day me-2 text-primary"></i> ' + item.dayName + '</span>' +
                            '<span class="badge bg-light text-dark border"><i class="bi bi-clock me-1"></i> من ' + item.startTime + ' إلى ' + item.endTime + '</span>' +
                            '</li>'
                        );
                    });
                }

                $scheduleContainer.removeClass('d-none');
            });
        }

        $specialtySelect.on('change', function () {
            const specialtyId = $(this).val();
            $doctorSelect.empty().append($('<option/>', {
                value: '',
                text: '-- جاري التحميل --'
            }));
            $scheduleContainer.addClass('d-none');

            if (!specialtyId) {
                $doctorSelect.empty().append($('<option/>', {
                    value: '',
                    text: '-- اختر التخصص أولاً --'
                }));
                return;
            }

            $.getJSON(doctorsUrl, { specialtyId: specialtyId }, function (data) {
                $doctorSelect.empty();

                if (data.length === 0) {
                    $doctorSelect.append($('<option/>', {
                        value: '',
                        text: '-- لا يوجد أطباء في هذا التخصص --'
                    }));
                } else {
                    $doctorSelect.append($('<option/>', {
                        value: '',
                        text: '-- اختر الطبيب --'
                    }));
                    $.each(data, function (_, item) {
                        $doctorSelect.append($('<option/>', {
                            value: item.id,
                            text: item.fullName
                        }));
                    });
                }
            });
        });

        $doctorSelect.on('change', loadDoctorSchedules);

        // Reload schedules if returning to the form with a doctor pre-selected
        if ($doctorSelect.val()) {
            loadDoctorSchedules();
        }
    });
})(jQuery);
