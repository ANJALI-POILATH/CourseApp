angular.module('courseApp')
    .factory('portalService', ['$http', function ($http) {
        function course(id) { return 'api/courses/' + id; }
        return {
            summary: function () { return $http.get('api/dashboard'); },
            notices: function () { return $http.get('api/notices'); },
            postNotice: function (notice) { return $http.post('api/notices', notice); },
            deleteNotice: function (id) { return $http.delete('api/notices/' + id); },
            classes: function () { return $http.get('api/classes'); },
            createClass: function (name) { return $http.post('api/classes', { name: name }); },
            deleteClass: function (id) { return $http.delete('api/classes/' + id); },
            assignClass: function (studentId, classId) { return $http.put('api/classes/students/' + studentId, { classId: classId }); },
            teachers: function () { return $http.get('api/teachers'); },
            assignTeacher: function (id, teacherId) { return $http.put(course(id) + '/teacher', { teacherId: teacherId }); },
            roster: function (id) { return $http.get(course(id) + '/students'); },
            enroll: function (id, studentId) { return $http.post(course(id) + '/students', { studentId: studentId }); },
            unenroll: function (id, studentId) { return $http.delete(course(id) + '/students/' + studentId); },
            attendance: function (id, date) { return $http.get(course(id) + '/attendance', { params: { date: date } }); },
            saveAttendance: function (id, body) { return $http.put(course(id) + '/attendance', body); },
            marks: function (id, exam) { return $http.get(course(id) + '/marks', { params: { exam: exam } }); },
            saveMarks: function (id, body) { return $http.put(course(id) + '/marks', body); },
            report: function () { return $http.get('api/me/report'); }
        };
    }])

    // Runs a request, shows its error or success message on the controller, then refreshes.
    .factory('runAction', ['errorMessage', function (errorMessage) {
        return function (vm, request, success, refresh) {
            vm.error = '';
            vm.success = '';
            return request.then(function () {
                vm.success = success;
                return refresh && refresh();
            }, function (response) {
                vm.error = errorMessage(response, 'Something went wrong.');
                return refresh && refresh();
            });
        };
    }])

    .controller('DashboardController', ['authService', 'portalService', 'errorMessage',
        function (authService, portalService, errorMessage) {
            var vm = this;
            function failed(response) { vm.error = errorMessage(response, 'Could not load the dashboard.'); }
            vm.name = authService.getName();
            vm.role = authService.getRole();
            portalService.summary().then(function (r) { vm.summary = r.data; }, failed);
            portalService.notices().then(function (r) { vm.notices = r.data.slice(0, 3); }, failed);
        }])

    .controller('NoticeController', ['$window', 'authService', 'portalService', 'runAction', 'errorMessage',
        function ($window, authService, portalService, runAction, errorMessage) {
            var vm = this;
            vm.canPost = authService.canManageCourses();
            vm.form = {};

            vm.load = function () {
                return portalService.notices().then(function (r) { vm.notices = r.data; }, function (r) {
                    vm.error = errorMessage(r, 'Could not load notices.');
                });
            };
            // The API also checks ownership; this only decides whether to show the button.
            vm.canDelete = function (notice) {
                return authService.isAdmin() || (vm.canPost && notice.postedByName === authService.getName());
            };
            vm.post = function () {
                return runAction(vm, portalService.postNotice(vm.form).then(function () { vm.form = {}; }),
                    'Notice posted.', vm.load);
            };
            vm.remove = function (notice) {
                if (!$window.confirm('Delete "' + notice.title + '"?')) { return; }
                return runAction(vm, portalService.deleteNotice(notice.noticeId), 'Notice deleted.', vm.load);
            };
            vm.load();
        }])

    .controller('ClassController', ['$window', 'portalService', 'runAction', 'errorMessage',
        function ($window, portalService, runAction, errorMessage) {
            var vm = this;
            vm.load = function () {
                return portalService.classes().then(function (r) {
                    vm.classes = r.data.classes;
                    vm.students = r.data.students;
                }, function (r) { vm.error = errorMessage(r, 'Could not load classes.'); });
            };
            vm.add = function () {
                return runAction(vm, portalService.createClass(vm.newName).then(function () { vm.newName = ''; }),
                    'Class added.', vm.load);
            };
            vm.remove = function (item) {
                if (!$window.confirm('Delete class ' + item.name + '?')) { return; }
                return runAction(vm, portalService.deleteClass(item.classId), 'Class deleted.', vm.load);
            };
            vm.assign = function (student) {
                return runAction(vm, portalService.assignClass(student.userId, student.classId), 'Class updated.', vm.load);
            };
            vm.load();
        }])

    .controller('ManageCourseController', ['$routeParams', '$filter', 'authService', 'courseService', 'portalService', 'runAction', 'errorMessage',
        function ($routeParams, $filter, authService, courseService, portalService, runAction, errorMessage) {
            var vm = this;
            var id = +$routeParams.id;
            vm.isAdmin = authService.isAdmin();
            vm.date = new Date();
            vm.exam = { name: 'Midterm', max: 100 };

            function failed(response) { vm.error = errorMessage(response, 'Could not load the course.'); }
            function day() { return $filter('date')(vm.date, 'yyyy-MM-dd'); }

            vm.loadAttendance = function () {
                if (!vm.date) { return; }
                return portalService.attendance(id, day()).then(function (r) {
                    vm.attendance = r.data.map(function (row) {
                        row.isPresent = row.isPresent !== false; // not yet marked starts as present
                        return row;
                    });
                }, failed);
            };
            vm.loadMarks = function () {
                if (!vm.exam.name) { return; }
                return portalService.marks(id, vm.exam.name).then(function (r) {
                    vm.marks = r.data;
                    r.data.forEach(function (row) {
                        if (row.maxScore !== null) { vm.exam.max = row.maxScore; }
                    });
                }, failed);
            };
            vm.loadRoster = function () {
                return portalService.roster(id).then(function (r) {
                    vm.roster = r.data;
                    vm.loadAttendance();
                    vm.loadMarks();
                }, failed);
            };

            vm.enroll = function () {
                return runAction(vm, portalService.enroll(id, vm.studentId).then(function () { vm.studentId = null; }),
                    'Student enrolled.', vm.loadRoster);
            };
            vm.unenroll = function (student) {
                return runAction(vm, portalService.unenroll(id, student.userId), 'Student removed.', vm.loadRoster);
            };
            vm.saveAttendance = function () {
                return runAction(vm, portalService.saveAttendance(id, { date: day(), entries: vm.attendance }),
                    'Attendance saved.', vm.loadAttendance);
            };
            vm.saveMarks = function () {
                // Students left blank are not saved.
                var entries = vm.marks.filter(function (row) { return angular.isNumber(row.score); });
                return runAction(vm, portalService.saveMarks(id, { examName: vm.exam.name, maxScore: vm.exam.max, entries: entries }),
                    'Marks saved.', vm.loadMarks);
            };
            vm.assignTeacher = function () {
                return runAction(vm, portalService.assignTeacher(id, vm.course.teacherId), 'Teacher updated.');
            };

            courseService.getAll().then(function (r) {
                vm.course = r.data.filter(function (c) { return c.courseId === id; })[0];
            }, failed);
            if (vm.isAdmin) {
                portalService.teachers().then(function (r) { vm.teachers = r.data; }, failed);
            }
            vm.loadRoster();
        }])

    .controller('ReportController', ['portalService', 'errorMessage', function (portalService, errorMessage) {
        var vm = this;
        vm.percent = function (course) {
            return course.daysTotal ? Math.round(100 * course.daysPresent / course.daysTotal) + '%' : 'Not marked yet';
        };
        portalService.report().then(function (r) { vm.report = r.data; }, function (r) {
            vm.error = errorMessage(r, 'Could not load your report.');
        });
    }]);
